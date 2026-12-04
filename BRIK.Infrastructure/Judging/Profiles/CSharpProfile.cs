using System.IO;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Judging.Profiles
{
    /// <summary>
    /// C# compiled by the judge's own Roslyn csc (&lt;judgeRoot&gt;\roslyn, from Microsoft.Net.Compilers.Toolset
    /// tasks\net472) and run on .NET Framework 4.x.
    /// </summary>
    internal sealed class CSharpProfile : ILanguageProfile
    {
        /// <summary>
        /// C# 7.3 is the newest language version Microsoft supports on .NET Framework. The installed csc
        /// accepts up to 15.0, but many newer features need runtime types that net4x lacks (records/init →
        /// IsExternalInit, ranges → System.Index/Range, default interface members → runtime support), which
        /// would surface as confusing compile/runtime errors. Pinning 7.3 keeps judging deterministic and
        /// independent of which toolset version is copied to C:\brik-judge\roslyn.
        /// </summary>
        internal const string LanguageVersion = "7.3";

        internal const string ExecutableName = "main.exe";

        public Language Language { get { return Language.CSharp; } }

        public string SourceFileName { get { return "main.cs"; } }

        public ToolCommand Compile(string judgeRoot, string slotDir)
        {
            // Only absolute, system-generated paths are passed (no '@' response files, no wildcards).
            // csc.rsp next to csc.exe supplies the usual framework references (System.Core, System.Linq...).
            return new ToolCommand(
                Path.Combine(judgeRoot, "roslyn", "csc.exe"),
                "-nologo",
                "-optimize+",
                "-langversion:" + LanguageVersion,
                "-target:exe",
                "-out:" + Path.Combine(slotDir, ExecutableName),
                Path.Combine(slotDir, SourceFileName));
        }

        public ToolCommand Run(string judgeRoot, string slotDir)
        {
            // Fixed name slots\N\main.exe: Windows Firewall blocks programs by exact path (no wildcards).
            return new ToolCommand(Path.Combine(slotDir, ExecutableName));
        }
    }
}
