using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Judging.Profiles
{
    /// <summary>
    /// Strategy: how to compile and run one language with the judge toolchain under C:\brik-judge.
    /// Lives in Infrastructure because it is made of executable paths and command-line flags.
    /// </summary>
    internal interface ILanguageProfile
    {
        Language Language { get; }

        /// <summary>Fixed file name of the source inside the slot (main.py / main.cs).</summary>
        string SourceFileName { get; }

        /// <summary>Compile command, or null for interpreted languages.</summary>
        ToolCommand Compile(string judgeRoot, string slotDir);

        ToolCommand Run(string judgeRoot, string slotDir);
    }
}
