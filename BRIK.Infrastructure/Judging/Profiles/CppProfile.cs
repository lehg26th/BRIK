using System.IO;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Judging.Profiles
{
    /// <summary>
    /// C++ compiled by the judge's own MinGW-w64 g++ (&lt;judgeRoot&gt;\mingw\bin\g++.exe) into a statically
    /// linked native executable (<c>main.exe</c>).
    /// </summary>
    internal sealed class CppProfile : ILanguageProfile
    {
        internal const string LanguageStandard = "c++17";
        internal const string ExecutableName = "main.exe";

        public Language Language { get { return Language.Cpp; } }

        public string SourceFileName { get { return "main.cpp"; } }

        public ToolCommand Compile(string judgeRoot, string slotDir)
        {
            // Only absolute, system-generated paths are passed (no '@' response files, no wildcards).
            // -static: main.exe runs in the sandbox without needing MinGW DLLs on PATH.
            return new ToolCommand(
                Path.Combine(judgeRoot, "mingw", "bin", "g++.exe"),
                "-O2",
                "-std=" + LanguageStandard,
                "-static",
                "-o",
                Path.Combine(slotDir, ExecutableName),
                Path.Combine(slotDir, SourceFileName));
        }

        public ToolCommand Run(string judgeRoot, string slotDir)
        {
            // Fixed name slots\N\main.exe: Windows Firewall blocks programs by exact path (no wildcards).
            return new ToolCommand(Path.Combine(slotDir, ExecutableName));
        }
    }
}
