using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Runs untrusted user code in an isolated sandbox (implemented in Infrastructure; never in IIS).
    /// </summary>
    public interface ICodeRunner
    {
        /// <summary>
        /// Waits for a free slot and prepares it with <paramref name="sourceCode"/>.
        /// The caller must dispose the returned session.
        /// </summary>
        /// <exception cref="System.NotSupportedException">The language has no toolchain yet.</exception>
        Task<ISandboxSession> StartAsync(Language language, string sourceCode, SandboxLimits limits, CancellationToken ct);
    }
}
