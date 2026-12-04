using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Infrastructure.Judging.Profiles;
using BRIK.Infrastructure.Judging.Sandbox;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>
    /// One rented slot holding the source of one submission. Compile and every run go through
    /// <see cref="ProcessRunner"/> (Job Object + brik-runner when configured). Dispose cleans and returns the
    /// slot, or quarantines it when it cannot be cleaned.
    /// </summary>
    internal sealed class LocalSandboxSession : ISandboxSession
    {
        internal const int MaxCompileMessageLength = 4096;
        internal const string CompileTimedOutMessage = "Compilation timed out.";

        /// <summary>csc/g++ need far more than a typical problem's memory limit.</summary>
        internal const long CompileMemoryBytes = 1024L * 1024 * 1024;

        /// <summary>g++ spawns cc1plus, as, ld; csc stays in one process.</summary>
        internal const int CompileActiveProcesses = 8;

        /// <summary>Compiler output cap (both stdout and, via ProcessRunner, stderr).</summary>
        internal const int CompileMaxOutputBytes = 64 * 1024;

        /// <summary>Per-process CPU backstop beyond the time limit; the wall-clock timeout is the real limit.</summary>
        internal const int RunCpuBackstopExtraMs = 1000;

        private const string TruncationMarker = "\n... (truncated)";

        private readonly int _slot;
        private readonly string _slotDir;
        private readonly ILanguageProfile _profile;
        private readonly SandboxLimits _limits;
        private readonly ProcessRunner _processRunner;
        private readonly SlotPool _slots;
        private readonly JudgeOptions _options;

        private int _disposed;
        private bool _compiled;

        public LocalSandboxSession(
            int slot,
            string slotDir,
            ILanguageProfile profile,
            SandboxLimits limits,
            ProcessRunner processRunner,
            SlotPool slots,
            JudgeOptions options)
        {
            if (string.IsNullOrWhiteSpace(slotDir)) throw new ArgumentException("Slot directory is required.", "slotDir");
            if (profile == null) throw new ArgumentNullException("profile");
            if (limits == null) throw new ArgumentNullException("limits");
            if (processRunner == null) throw new ArgumentNullException("processRunner");
            if (slots == null) throw new ArgumentNullException("slots");
            if (options == null) throw new ArgumentNullException("options");

            _slot = slot;
            _slotDir = slotDir;
            _profile = profile;
            _limits = limits;
            _processRunner = processRunner;
            _slots = slots;
            _options = options;
        }

        public async Task<CompileResult> CompileAsync(CancellationToken ct)
        {
            ThrowIfDisposed();

            var command = _profile.Compile(_options.JudgeRoot, _slotDir);
            if (command == null)
            {
                _compiled = true;
                return CompileResult.NotNeeded;
            }

            // The compiler also runs as brik-runner inside a job: the source is untrusted
            // (e.g. #include "D:\...\ConnectionStrings.config" would echo the file in the error output).
            var jobLimits = new JobLimits(CompileMemoryBytes, CompileActiveProcesses, _options.CompileTimeoutMs);
            var result = await _processRunner.RunAsync(
                command.Exe, command.Args, _slotDir, null,
                _options.CompileTimeoutMs, CompileMaxOutputBytes, jobLimits, ct).ConfigureAwait(false);

            if (result.TimedOut) return new CompileResult(false, CompileTimedOutMessage);

            var message = SanitizeCompilerMessage(
                result.Stderr, result.Stdout, _slotDir, _options.JudgeRoot, MaxCompileMessageLength);
            var success = result.ExitCode == 0;
            _compiled = success;
            return new CompileResult(success, message);
        }

        public async Task<RunResult> RunAsync(string stdin, CancellationToken ct)
        {
            ThrowIfDisposed();
            if (!_compiled)
                throw new InvalidOperationException("CompileAsync must succeed before RunAsync.");

            var command = _profile.Run(_options.JudgeRoot, _slotDir);
            var memoryBytes = (long)_limits.MemoryLimitMb * 1024L * 1024L;

            // One active process: no child processes (fork bombs, cmd.exe, powershell).
            var jobLimits = new JobLimits(memoryBytes, 1, _limits.TimeLimitMs + RunCpuBackstopExtraMs);
            var wallClockMs = _limits.TimeLimitMs + _options.ExecOverheadMs;

            var result = await _processRunner.RunAsync(
                command.Exe, command.Args, _slotDir, stdin,
                wallClockMs, _limits.MaxOutputBytes, jobLimits, ct).ConfigureAwait(false);

            return new RunResult(
                result.TimedOut,
                IsOutOfMemory(result.TimedOut, result.ExitCode, result.PeakMemoryBytes, memoryBytes),
                result.ExitCode,
                result.Stdout,
                result.OutputTruncated,
                result.ElapsedMs);
        }

        public void Dispose()
        {
            // Idempotent: the slot must be returned exactly once.
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

            Exception cleanError;
            try
            {
                cleanError = CleanWithRetry(_slotDir);
            }
            catch
            {
                // Unexpected failure: never lose the slot silently; the next rent cleans it again.
                _slots.Return(_slot);
                throw;
            }

            if (cleanError == null)
            {
                _slots.Return(_slot);
            }
            else
            {
                // User code left something the worker cannot delete: keep the slot out of service so a
                // poisoned slot can never block judging (the remaining slots keep working).
                LocalProcessCodeRunner.QuarantineSlot(_slots, _slot, _slotDir, cleanError);
            }
        }

        /// <summary>Returns null when cleaned, otherwise the last slot fault after the retries.</summary>
        private static Exception CleanWithRetry(string slotDir)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    SlotDirectory.Clean(slotDir);
                    return null;
                }
                catch (Exception ex) when (LocalProcessCodeRunner.IsSlotFault(ex))
                {
                    if (attempt >= LocalProcessCodeRunner.CleanAttempts) return ex;
                }

                // Dispose is synchronous; a file can stay locked a moment after the job was terminated.
                Thread.Sleep(LocalProcessCodeRunner.CleanRetryDelayMs);
            }
        }

        /// <summary>
        /// A job memory limit makes allocations fail, so the program dies with a non-zero exit
        /// (MemoryError, OutOfMemoryException, bad_alloc). Heuristic: non-zero exit, not a timeout, and the
        /// peak committed memory reached ≥ 90% of the limit. One huge allocation that fails early is a
        /// RuntimeError (documented limitation).
        /// </summary>
        internal static bool IsOutOfMemory(bool timedOut, int exitCode, long peakMemoryBytes, long memoryLimitBytes)
        {
            if (timedOut || exitCode == 0 || memoryLimitBytes <= 0) return false;
            return peakMemoryBytes >= memoryLimitBytes * 9 / 10;
        }

        /// <summary>
        /// Combines compiler stderr + stdout, removes the slot directory and judge root (never expose internal
        /// paths), trims and cuts to at most <paramref name="maxLength"/> characters. Returns null when empty.
        /// </summary>
        internal static string SanitizeCompilerMessage(
            string stderr, string stdout, string slotDir, string judgeRoot, int maxLength)
        {
            if (maxLength <= 0) throw new ArgumentOutOfRangeException("maxLength");

            var text = ((stderr ?? string.Empty) + "\n" + (stdout ?? string.Empty)).Replace("\r\n", "\n");

            // Longest first: "C:\brik-judge\slots\0\main.cs(3,5)" → "main.cs(3,5)", then any other judge path.
            text = RemovePath(text, slotDir);
            text = RemovePath(text, judgeRoot);
            text = text.Trim();

            if (text.Length == 0) return null;
            if (text.Length <= maxLength) return text;

            var keep = Math.Max(0, maxLength - TruncationMarker.Length);
            return (text.Substring(0, keep) + TruncationMarker).Substring(0, maxLength);
        }

        private static string RemovePath(string text, string path)
        {
            if (string.IsNullOrEmpty(path)) return text;

            var trimmed = path.TrimEnd('\\', '/');
            if (trimmed.Length == 0) return text;

            // Match both separator styles and any casing (compilers may print either).
            var pattern = Regex.Escape(trimmed).Replace(@"\\", @"[\\/]") + @"[\\/]?";

            return Regex.Replace(text, pattern, string.Empty, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0) throw new ObjectDisposedException("LocalSandboxSession");
        }
    }
}
