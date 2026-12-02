using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    /// <summary>
    /// Generates starter code for a problem in C#, Python 3, or C++ from its BR-24 signature (F-14).
    /// Uses the single <see cref="FunctionSignatureParser"/> in Application.
    /// </summary>
    public interface ICodeTemplateGenerator
    {
        Result<string> Generate(string signatureJson, Language language);

        Result<string> Generate(FunctionSignature signature, Language language);
    }
}
