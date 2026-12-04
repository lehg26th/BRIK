using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Strategy: how to wrap the user's code with a judge driver for one <see cref="Domain.Enums.Language"/>.
    /// Adding a language (e.g. C++ in T35) means adding one implementation and registering it in
    /// <see cref="JudgeProgramServiceCollectionExtensions.AddJudgePrograms"/>; nothing else changes.
    /// </summary>
    public interface IJudgeDriverStrategy
    {
        Language Language { get; }

        /// <summary>
        /// The complete source file. <paramref name="signature"/> is already BR-24 valid (safe identifiers),
        /// so names can be pasted into code; <paramref name="userCode"/> is never interpreted, only embedded.
        /// </summary>
        string BuildProgram(FunctionSignature signature, string userCode);
    }
}
