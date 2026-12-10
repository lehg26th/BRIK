using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    /// <summary>
    /// Strategy for generating starter code from a parsed <see cref="FunctionSignature"/>
    /// for a specific <see cref="Domain.Enums.Language"/>.
    /// </summary>
    public interface ILanguageCodeTemplateStrategy
    {
        Language Language { get; }

        string Generate(FunctionSignature signature);
    }
}
