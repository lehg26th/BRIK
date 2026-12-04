using System;
using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// One judging session: a private working slot holding the source of one language, used for the
    /// compile step and for every test run. Dispose releases (and cleans) the slot.
    /// </summary>
    public interface ISandboxSession : IDisposable
    {
        /// <summary>Compiles the source; returns <see cref="CompileResult.NotNeeded"/> for interpreted languages.</summary>
        Task<CompileResult> CompileAsync(CancellationToken ct);

        /// <summary>Runs the program once with the given stdin. Requires a successful compile first (if any).</summary>
        Task<RunResult> RunAsync(string stdin, CancellationToken ct);
    }
}
