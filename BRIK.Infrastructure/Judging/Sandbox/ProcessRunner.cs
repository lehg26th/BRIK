using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// Starts one untrusted process inside a fresh <see cref="JobObject"/>, optionally as the
    /// low-privilege runner account, feeds stdin, captures size-capped stdout/stderr and enforces a
    /// wall-clock timeout by terminating the whole job.
    /// <para>
    /// When <see cref="RunnerCredentials"/> is null this is DEMO MODE: the process runs as the current
    /// user and only the Job Object limits apply (no ACL / firewall isolation).
    /// </para>
    /// </summary>
    internal sealed class ProcessRunner
    {
        /// <summary>Stderr is only used for compile errors / diagnostics, so a small cap is enough.</summary>
        internal const int MaxStderrBytes = 64 * 1024;

        /// <summary>How long to wait for the OS to report exit after the job was terminated.</summary>
        private const int ExitGraceMs = 5000;

        /// <summary>
        /// T17-M4: how long to keep reading stdout/stderr (and writing stdin) after the job was terminated and
        /// the process exited. Pipes reach EOF immediately unless something still holds a handle.
        /// </summary>
        internal const int OutputDrainGraceMs = 2000;

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Serialises the Console.InputEncoding check/normalisation with Process.Start.</summary>
        private static readonly object StdinEncodingGate = new object();

        private readonly RunnerCredentials _credentials;

        public ProcessRunner(RunnerCredentials credentials)
        {
            _credentials = credentials;
        }

        /// <summary>True when no runner account is configured (process runs as the current user).</summary>
        public bool IsDemoMode
        {
            get { return _credentials == null; }
        }

        public async Task<ProcessResult> RunAsync(
            string exe,
            IReadOnlyList<string> args,
            string workDir,
            string stdin,
            int timeoutMs,
            int maxOutputBytes,
            JobLimits limits,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(exe))
            {
                throw new ArgumentException("Executable path is required.", "exe");
            }

            if (string.IsNullOrWhiteSpace(workDir))
            {
                throw new ArgumentException("Working directory is required.", "workDir");
            }

            if (timeoutMs <= 0)
            {
                throw new ArgumentOutOfRangeException("timeoutMs", "Timeout must be greater than 0.");
            }

            if (maxOutputBytes <= 0)
            {
                throw new ArgumentOutOfRangeException("maxOutputBytes", "Output limit must be greater than 0.");
            }

            if (limits == null)
            {
                throw new ArgumentNullException("limits");
            }

            ct.ThrowIfCancellationRequested();

            var psi = CreateStartInfo(exe, args, workDir);

            using (var job = new JobObject(limits))
            using (var process = new Process { StartInfo = psi, EnableRaisingEvents = true })
            {
                var exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                process.Exited += (s, e) => exited.TrySetResult(true);

                var stopwatch = Stopwatch.StartNew();
                StartWithoutStdinPreamble(process);

                // Security: limits only apply once the process is in the job. If that fails the
                // process must not keep running unconstrained.
                try
                {
                    job.Assign(process);
                }
                catch
                {
                    KillQuietly(process);
                    throw;
                }

                // Read stdout/stderr concurrently with writing stdin so a full pipe never deadlocks.
                var stdoutCapture = new CappedCapture(maxOutputBytes);
                var stderrCapture = new CappedCapture(MaxStderrBytes);
                var stdoutTask = ReadCappedAsync(process.StandardOutput.BaseStream, stdoutCapture);
                var stderrTask = ReadCappedAsync(process.StandardError.BaseStream, stderrCapture);
                var stdinTask = WriteStdinAsync(process.StandardInput.BaseStream, stdin);

                var timedOut = false;
                var canceled = false;
                using (var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    var delay = Task.Delay(timeoutMs, delayCts.Token);
                    var first = await Task.WhenAny(exited.Task, delay).ConfigureAwait(false);
                    if (first != exited.Task)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            canceled = true;
                        }
                        else
                        {
                            timedOut = true;
                        }
                    }

                    delayCts.Cancel(); // release the timer when the process finished early
                }

                var elapsedMs = (int)stopwatch.ElapsedMilliseconds;

                // Always terminate the job: on timeout/cancel this kills the whole tree; after a normal
                // exit it kills leftover children that could otherwise keep the output pipes open.
                if (!job.Terminate())
                {
                    KillQuietly(process);
                }

                await WaitForExitAsync(process, exited.Task).ConfigureAwait(false);

                // Stdin errors (process exited / closed stdin before reading all input) are expected and
                // swallowed inside WriteStdinAsync; a write that never finishes is abandoned after the grace.
                await CompletesWithinAsync(stdinTask, OutputDrainGraceMs).ConfigureAwait(false);

                // T17-M4: the job is terminated and the process has exited, so the pipes normally hit EOF at
                // once. If something still holds a write end open, stop waiting after a grace period, keep
                // what was captured and mark the output incomplete (the job never hangs). Disposing the
                // Process (end of using) closes our read ends and ends the pending reads.
                var outputComplete = await CompletesWithinAsync(
                    Task.WhenAll(stdoutTask, stderrTask), OutputDrainGraceMs).ConfigureAwait(false);

                var stdout = stdoutCapture.Snapshot();
                var stderr = stderrCapture.Snapshot();
                var peakMemory = job.PeakProcessMemoryBytes;

                if (canceled)
                {
                    throw new OperationCanceledException(ct);
                }

                return new ProcessResult(
                    process.ExitCode,
                    stdout.Text,
                    stderr.Text,
                    timedOut,
                    stdout.Truncated,
                    peakMemory,
                    elapsedMs,
                    !outputComplete);
            }
        }

        /// <summary>
        /// Starts <paramref name="process"/> so that the child's stdin pipe begins with the runner's bytes only.
        /// <para>
        /// Why: on .NET Framework, Process.Start wraps the redirected stdin in
        /// <c>new StreamWriter(pipe, Console.InputEncoding)</c> and sets <c>AutoFlush = true</c>; that flush writes
        /// the encoding preamble into the pipe. A console on code page 65001 yields UTF-8 WITH BOM, so the child
        /// read EF BB BF before the test input (Python: "JSONDecodeError: Unexpected UTF-8 BOM").
        /// <c>ProcessStartInfo.StandardInputEncoding</c> does not exist on net472, so the only lever is
        /// Console.InputEncoding itself. It is replaced by the SAME code page without preamble (SetConsoleCP is
        /// called with an unchanged value, decoding of Console.In is identical), so the change is kept rather
        /// than restored: restoring would only re-arm the bug for the next start. Covers compile and run, demo
        /// mode and brik-runner (CreateProcessWithLogonW uses the same StreamWriter code path).
        /// Fail-closed: if a preamble cannot be removed the job fails instead of judging corrupted input.
        /// </para>
        /// </summary>
        private static void StartWithoutStdinPreamble(Process process)
        {
            lock (StdinEncodingGate)
            {
                EnsureConsoleInputEncodingHasNoPreamble();
                process.Start();
            }
        }

        internal static void EnsureConsoleInputEncodingHasNoPreamble()
        {
            var current = Console.InputEncoding;
            if (current == null || current.GetPreamble().Length == 0)
            {
                return;
            }

            var replacement = WithoutPreamble(current);
            if (replacement == null)
            {
                throw new InvalidOperationException(
                    "Console.InputEncoding (" + current.WebName + ") writes a preamble into the child's stdin and has no preamble-free equivalent.");
            }

            try
            {
                Console.InputEncoding = replacement;
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException(
                    "Cannot remove the preamble of Console.InputEncoding (" + current.WebName + ").", ex);
            }

            if (Console.InputEncoding.GetPreamble().Length != 0)
            {
                throw new InvalidOperationException(
                    "Console.InputEncoding (" + current.WebName + ") still has a preamble after normalisation.");
            }

            Trace.TraceInformation(
                "Console.InputEncoding {0} (code page {1}) had a preamble; replaced by the preamble-free variant so child stdin stays clean.",
                current.WebName, current.CodePage);
        }

        /// <summary>Same code page and byte order, no preamble; null when no such variant is known.</summary>
        private static Encoding WithoutPreamble(Encoding encoding)
        {
            switch (encoding.CodePage)
            {
                case 65001: return new UTF8Encoding(false);
                case 1200: return new UnicodeEncoding(false, false);
                case 1201: return new UnicodeEncoding(true, false);
                case 12000: return new UTF32Encoding(false, false);
                case 12001: return new UTF32Encoding(true, false);
                default: return null;
            }
        }

        private ProcessStartInfo CreateStartInfo(string exe, IReadOnlyList<string> args, string workDir)
        {
            // No shell: arguments are escaped per CommandLineToArgvW, never passed through cmd /c.
            var psi = new ProcessStartInfo(exe, CommandLine.Escape(args))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                ErrorDialog = false,
                WorkingDirectory = workDir,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Utf8NoBom,
                StandardErrorEncoding = Utf8NoBom
            };

            ApplySandboxEnvironment(psi.EnvironmentVariables, exe, workDir);

            if (_credentials != null)
            {
                // CreateProcessWithLogonW under the low-privilege account (ACL Deny on the project,
                // firewall-blocked). The profile is not loaded: faster and nothing persists there.
                psi.UserName = _credentials.UserName;
                psi.Password = _credentials.Password;
                psi.LoadUserProfile = false;
            }

            return psi;
        }

        /// <summary>
        /// T17-M1: the child never inherits the worker's environment (connection strings, secrets, user paths
        /// of the worker account). Only this whitelist is set:
        /// <list type="bullet">
        /// <item>SystemRoot, windir, SystemDrive, NUMBER_OF_PROCESSORS, PROCESSOR_ARCHITECTURE: copied from the
        /// worker (the Windows loader, CRT and .NET Framework need them).</item>
        /// <item>PATH: the directory of the executable (toolchain: python\, mingw\bin\ for cc1plus/as/ld DLLs,
        /// roslyn\; slot dir for main.exe) + %SystemRoot%\System32.</item>
        /// <item>TEMP/TMP: the slot directory (brik-runner cannot write the worker's %TEMP%; g++/csc need one).</item>
        /// <item>PYTHONIOENCODING=utf-8, PYTHONDONTWRITEBYTECODE=1, PYTHONNOUSERSITE=1: belt and braces, the
        /// Python profile already passes -I -B -X utf8.</item>
        /// </list>
        /// No USERPROFILE/APPDATA (LoadUserProfile = false): csc, g++ and python do not need them.
        /// </summary>
        internal static void ApplySandboxEnvironment(StringDictionary env, string exe, string workDir)
        {
            if (env == null) throw new ArgumentNullException("env");

            var systemDirectory = Environment.SystemDirectory;
            var systemRoot = Environment.GetEnvironmentVariable("SystemRoot");
            if (string.IsNullOrEmpty(systemRoot)) systemRoot = Path.GetDirectoryName(systemDirectory);

            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive");
            if (string.IsNullOrEmpty(systemDrive)) systemDrive = Path.GetPathRoot(systemRoot).TrimEnd('\\');

            var processorArchitecture = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE");
            if (string.IsNullOrEmpty(processorArchitecture))
                processorArchitecture = Environment.Is64BitOperatingSystem ? "AMD64" : "x86";

            env.Clear();
            env["SystemRoot"] = systemRoot;
            env["windir"] = systemRoot;
            env["SystemDrive"] = systemDrive;
            env["NUMBER_OF_PROCESSORS"] = Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture);
            env["PROCESSOR_ARCHITECTURE"] = processorArchitecture;

            var exeDirectory = Path.GetDirectoryName(exe);
            env["PATH"] = string.IsNullOrEmpty(exeDirectory) ? systemDirectory : exeDirectory + ";" + systemDirectory;

            env["TEMP"] = workDir;
            env["TMP"] = workDir;

            env["PYTHONIOENCODING"] = "utf-8";
            env["PYTHONDONTWRITEBYTECODE"] = "1";
            env["PYTHONNOUSERSITE"] = "1";
        }

        /// <summary>
        /// True only when <paramref name="task"/> ran to completion within <paramref name="graceMs"/>
        /// (a faulted or cancelled read means the output may be incomplete); never throws.
        /// </summary>
        private static async Task<bool> CompletesWithinAsync(Task task, int graceMs)
        {
            var first = await Task.WhenAny(task, Task.Delay(graceMs)).ConfigureAwait(false);
            if (first != task)
            {
                // Abandoned: observe a late fault so it never becomes an unobserved task exception.
                var observer = task.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                return false;
            }

            if (task.IsFaulted)
            {
                var ignored = task.Exception;   // observed
            }

            return task.Status == TaskStatus.RanToCompletion;
        }

        private static async Task WaitForExitAsync(Process process, Task exited)
        {
            var first = await Task.WhenAny(exited, Task.Delay(ExitGraceMs)).ConfigureAwait(false);
            if (first != exited)
            {
                KillQuietly(process);
            }

            // Exit is already signalled (or the process was just killed), so this returns promptly and
            // guarantees ExitCode is available.
            if (!process.WaitForExit(ExitGraceMs))
            {
                throw new InvalidOperationException("Sandboxed process did not exit after termination.");
            }
        }

        private static async Task WriteStdinAsync(Stream stdin, string input)
        {
            try
            {
                // Write raw UTF-8 bytes: on .NET Framework StandardInput uses the console code page, not UTF-8.
                using (stdin)
                {
                    if (!string.IsNullOrEmpty(input))
                    {
                        var bytes = Utf8NoBom.GetBytes(input);
                        await stdin.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                        await stdin.FlushAsync().ConfigureAwait(false);
                    }
                }
            }
            catch (IOException)
            {
                // The process exited / closed stdin before reading all input: expected.
            }
            catch (ObjectDisposedException)
            {
            }
        }

        /// <summary>
        /// Reads to EOF into <paramref name="capture"/> (which keeps at most its cap; the rest is read and
        /// discarded so the child never blocks on a full pipe). Never throws for a broken/closed pipe.
        /// </summary>
        private static async Task ReadCappedAsync(Stream stream, CappedCapture capture)
        {
            var buffer = new byte[8192];
            try
            {
                int read;
                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                {
                    capture.Append(buffer, read);
                }
            }
            catch (IOException)
            {
                // Broken pipe after the job was terminated: keep what was captured.
            }
            catch (ObjectDisposedException)
            {
                // Process disposed after the drain grace expired (T17-M4).
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static void KillQuietly(Process process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill();
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (Win32Exception)
            {
            }
        }

        /// <summary>
        /// Size-capped output buffer shared between the reader task and RunAsync, so the captured part can be
        /// taken even when the reader is abandoned after the drain grace (T17-M4).
        /// </summary>
        private sealed class CappedCapture
        {
            private readonly object _gate = new object();
            private readonly MemoryStream _kept = new MemoryStream();
            private readonly int _maxBytes;
            private bool _truncated;

            public CappedCapture(int maxBytes)
            {
                _maxBytes = maxBytes;
            }

            public void Append(byte[] buffer, int count)
            {
                lock (_gate)
                {
                    var room = _maxBytes - (int)_kept.Length;
                    if (room > 0)
                    {
                        _kept.Write(buffer, 0, Math.Min(room, count));
                    }

                    if (count > room)
                    {
                        _truncated = true;
                    }
                }
            }

            public CapturedOutput Snapshot()
            {
                lock (_gate)
                {
                    return new CapturedOutput(Utf8NoBom.GetString(_kept.GetBuffer(), 0, (int)_kept.Length), _truncated);
                }
            }
        }

        private sealed class CapturedOutput
        {
            public CapturedOutput(string text, bool truncated)
            {
                Text = text;
                Truncated = truncated;
            }

            public string Text { get; private set; }

            public bool Truncated { get; private set; }
        }
    }
}
