using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    /// <summary>
    /// Strategy for generating starter code from a parsed BR-24 <see cref="FunctionSignature"/>
    /// for a specific <see cref="Domain.Enums.Language"/> (F-14).
    /// </summary>
    public interface ILanguageCodeTemplateStrategy
    {
        Language Language { get; }

        string Generate(FunctionSignature signature);
    }
}
