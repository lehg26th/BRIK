using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// Builds a Windows command line following the CommandLineToArgvW / MSVCRT parsing rules
    /// (.NET Framework has no ProcessStartInfo.ArgumentList). Every argument is quoted so that no
    /// value can inject extra arguments. Never wrap commands in "cmd /c": cmd has different, unsafe rules.
    /// </summary>
    internal static class CommandLine
    {
        private static readonly char[] CharsNeedingQuotes = { ' ', '\t', '\n', '\v', '"' };

        public static string Escape(IEnumerable<string> args)
        {
            if (args == null)
            {
                return string.Empty;
            }

            return string.Join(" ", args.Select(Quote));
        }

        public static string Quote(string arg)
        {
            if (arg == null)
            {
                throw new ArgumentNullException("arg");
            }

            if (arg.Length > 0 && arg.IndexOfAny(CharsNeedingQuotes) < 0)
            {
                return arg;
            }

            var sb = new StringBuilder(arg.Length + 2);
            sb.Append('"');
            var backslashes = 0;
            foreach (var c in arg)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }

                if (c == '"')
                {
                    // Backslashes before a quote are doubled, plus one to escape the quote itself.
                    sb.Append('\\', (backslashes * 2) + 1).Append('"');
                }
                else
                {
                    sb.Append('\\', backslashes).Append(c);
                }

                backslashes = 0;
            }

            // Trailing backslashes are doubled so they do not escape the closing quote.
            sb.Append('\\', backslashes * 2).Append('"');
            return sb.ToString();
        }
    }
}
