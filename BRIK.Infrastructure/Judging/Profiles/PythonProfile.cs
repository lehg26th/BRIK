using System.IO;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Judging.Profiles
{
    /// <summary>Python 3 (embeddable distribution in &lt;judgeRoot&gt;\python). Interpreted: no compile step.</summary>
    internal sealed class PythonProfile : ILanguageProfile
    {
        public Language Language { get { return Language.Python; } }

        public string SourceFileName { get { return "main.py"; } }

        public ToolCommand Compile(string judgeRoot, string slotDir)
        {
            return null;
        }

        public ToolCommand Run(string judgeRoot, string slotDir)
        {
            // -I: isolated mode (ignores PYTHON* env vars and the user site-packages; the script dir is not
            //     added to sys.path, so a planted module next to main.py is not imported implicitly).
            // -B: do not write .pyc files.
            // -X utf8: UTF-8 mode for stdin/stdout. Needed because -I also ignores PYTHONIOENCODING, and
            //     without it piped stdio would use the ANSI code page (e.g. cp1252) on Windows.
            return new ToolCommand(
                Path.Combine(judgeRoot, "python", "python.exe"),
                "-I", "-B", "-X", "utf8", Path.Combine(slotDir, SourceFileName));
        }
    }
}
