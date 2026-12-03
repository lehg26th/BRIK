using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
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

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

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
                process.Start();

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
                var stdoutTask = ReadCappedAsync(process.StandardOutput.BaseStream, maxOutputBytes);
                var stderrTask = ReadCappedAsync(process.StandardError.BaseStream, MaxStderrBytes);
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

                try
                {
                    await stdinTask.ConfigureAwait(false);
                }
                catch (IOException)
                {
                    // The process exited / closed stdin before reading all input: expected.
                }
                catch (ObjectDisposedException)
                {
                }

                var stdout = await stdoutTask.ConfigureAwait(false);
                var stderr = await stderrTask.ConfigureAwait(false);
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
                    elapsedMs);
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

            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            // brik-runner cannot write to the worker user's %TEMP%; compilers need a writable temp dir.
            psi.EnvironmentVariables["TEMP"] = workDir;
            psi.EnvironmentVariables["TMP"] = workDir;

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

        /// <summary>
        /// Keeps at most <paramref name="maxBytes"/>; the rest is read and discarded so the child never
        /// blocks on a full pipe and the worker never buffers unbounded output.
        /// </summary>
        private static async Task<CapturedOutput> ReadCappedAsync(Stream stream, int maxBytes)
        {
            var kept = new MemoryStream();
            var buffer = new byte[8192];
            var truncated = false;
            try
            {
                int read;
                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                {
                    var room = maxBytes - (int)kept.Length;
                    if (room > 0)
                    {
                        kept.Write(buffer, 0, Math.Min(room, read));
                    }

                    if (read > room)
                    {
                        truncated = true;
                    }
                }
            }
            catch (IOException)
            {
                // Broken pipe after the job was terminated: keep what was captured.
            }
            catch (ObjectDisposedException)
            {
            }

            return new CapturedOutput(Utf8NoBom.GetString(kept.GetBuffer(), 0, (int)kept.Length), truncated);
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
