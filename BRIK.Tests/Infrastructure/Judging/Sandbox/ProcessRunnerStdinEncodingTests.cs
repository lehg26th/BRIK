using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Infrastructure.Judging.Sandbox;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// Console.InputEncoding is process-global state, so tests that change it must not run in parallel
    /// with anything else that starts child processes.
    /// </summary>
    [CollectionDefinition("ConsoleEncoding", DisableParallelization = true)]
    public sealed class ConsoleEncodingCollection
    {
    }

    /// <summary>
    /// Regression: when the host console input encoding is UTF-8 with a preamble (code page 65001), the
    /// .NET Framework Process class wraps the child's stdin in a StreamWriter(Console.InputEncoding) whose
    /// AutoFlush setter emits the 3-byte BOM (EF BB BF) into the pipe before any data written by the runner.
    /// The child then sees a BOM in front of the test input (JSONDecodeError in the Python driver).
    /// </summary>
    [Collection("ConsoleEncoding")]
    [Trait("Category", "Judge")]
    public sealed class ProcessRunnerStdinEncodingTests : IDisposable
    {
        private const long Mb = 1024L * 1024;
        private readonly string _workDir;
        private readonly ProcessRunner _runner = new ProcessRunner(null);
        private readonly Encoding _originalInputEncoding;

        public ProcessRunnerStdinEncodingTests()
        {
            _workDir = Path.Combine(Path.GetTempPath(), "brik-bom-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_workDir);
            _originalInputEncoding = TryGetInputEncoding();
        }

        public void Dispose()
        {
            try
            {
                if (_originalInputEncoding != null)
                {
                    Console.InputEncoding = _originalInputEncoding;
                }
            }
            catch (IOException)
            {
            }

            try { Directory.Delete(_workDir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private static Encoding TryGetInputEncoding()
        {
            try { return Console.InputEncoding; } catch (IOException) { return null; }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AllocConsole();

        /// <summary>Makes Console.InputEncoding a UTF-8 encoding WITH preamble; fails loudly if impossible.</summary>
        private static void SetBomInputEncoding()
        {
            var bom = new UTF8Encoding(true);
            try
            {
                Console.InputEncoding = bom;
            }
            catch (IOException)
            {
                // testhost may have no console attached: allocate one and retry.
                AllocConsole();
                Console.InputEncoding = bom;
            }

            var actual = Console.InputEncoding;
            Assert.True(actual.GetPreamble().Length == 3,
                "Precondition failed: Console.InputEncoding has no BOM preamble (" + actual.WebName + ", preamble="
                + actual.GetPreamble().Length + "); cannot reproduce.");
        }

        private Task<ProcessResult> Py(string code, string stdin)
        {
            return _runner.RunAsync(PythonFactAttribute.PythonPath, new[] { "-I", "-B", "-c", code }, _workDir, stdin,
                10000, 1024 * 1024, new JobLimits(512 * Mb, 1, 60000), CancellationToken.None);
        }

        [PythonFact]
        public async Task Stdin_WhenConsoleInputEncodingHasBom_FirstBytesAreExactlyTheInput()
        {
            SetBomInputEncoding();

            var r = await Py("import sys;print(sys.stdin.buffer.read(3).hex())", "[1,2]\n");

            Assert.Equal(0, r.ExitCode);
            Assert.False(r.Stdout.Trim().StartsWith("efbbbf", StringComparison.OrdinalIgnoreCase),
                "BOM leaked into child stdin: first bytes = " + r.Stdout.Trim());
            Assert.Equal("5b312c", r.Stdout.Trim());
        }

        [PythonFact]
        public async Task Stdin_WhenConsoleInputEncodingHasBom_JsonLoadsSucceeds()
        {
            SetBomInputEncoding();

            var r = await Py("import sys,json;print(json.loads(sys.stdin.readline())[0])", "[7,8]\n");

            Assert.Equal(0, r.ExitCode);
            Assert.Equal("7", r.Stdout.Trim());
        }
    }
}
