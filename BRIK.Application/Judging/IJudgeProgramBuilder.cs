using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Builds the program the judge compiles/runs (F-24): the user's code, written in the shape of the
    /// starter code (F-14, e.g. <c>class Solution</c>), plus a generated driver that reads the BR-25 input
    /// from stdin, calls the function and prints the return value as COMPACT JSON followed by "\n".
    /// <para>
    /// Separate from <see cref="Problems.Templates.ICodeTemplateGenerator"/> on purpose (ISP): the web only needs
    /// the starter code, only the JudgeWorker needs drivers. Both use the single <see cref="FunctionSignatureParser"/>.
    /// </para>
    /// Driver contract (every language):
    /// <list type="bullet">
    /// <item>stdout contains only the result line; what the user's code prints goes to stderr (discarded).</item>
    /// <item>An exception in the user's code (or an input that does not match the signature) is NOT caught:
    /// the process exits with a non-zero code, which the judge classifies as RuntimeError.</item>
    /// <item>stdin/stdout are UTF-8 without BOM.</item>
    /// </list>
    /// </summary>
    public interface IJudgeProgramBuilder
    {
        /// <summary>
        /// Failure: <see cref="JudgingErrorCodes.LanguageNotSupported"/> when no driver exists for
        /// <paramref name="language"/> (C++ until T35).
        /// </summary>
        Result<string> Build(FunctionSignature signature, string userCode, Language language);

        /// <summary>
        /// Parses <paramref name="signatureJson"/> first. Additional failure:
        /// <see cref="SignatureErrorCodes.SignatureInvalid"/>.
        /// </summary>
        Result<string> Build(string signatureJson, string userCode, Language language);
    }
}
