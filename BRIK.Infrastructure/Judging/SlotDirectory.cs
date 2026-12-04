using System;
using System.IO;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>Empties a slot directory that may contain files created by untrusted code.</summary>
    internal static class SlotDirectory
    {
        private const string ExtendedPrefix = @"\\?\";
        private const string ExtendedUncPrefix = @"\\?\UNC\";

        /// <summary>
        /// Deletes everything inside <paramref name="dir"/> (not the directory itself).
        /// <para>
        /// Security: the worker has Full Control where the runner only has Modify, so this must never
        /// follow a junction/symlink planted by user code (e.g. slots\0\x → D:\project): reparse points are
        /// removed as links, never recursed into. Read-only attributes set by user code are cleared first.
        /// </para>
        /// <para>
        /// All I/O uses the extended-length form (\\?\C:\...), so trees deeper than MAX_PATH and names Win32
        /// normally rejects (trailing dot/space, "nul", "con") can still be deleted. .NET Framework 4.6.2+
        /// supports this when Switch.System.IO.UseLegacyPathHandling / BlockLongPaths are false, which is the
        /// default for apps targeting 4.7.2 (JudgeWorker). Throws IOException / UnauthorizedAccessException
        /// when something still cannot be deleted (e.g. a DACL deny set by the runner): the caller quarantines the slot.
        /// </para>
        /// </summary>
        public static void Clean(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) throw new ArgumentException("Directory is required.", "dir");

            CleanExtended(ToExtendedPath(dir));
        }

        /// <summary>"C:\a" → "\\?\C:\a"; "\\server\share\a" → "\\?\UNC\server\share\a"; already extended → unchanged.</summary>
        internal static string ToExtendedPath(string path)
        {
            if (path.StartsWith(ExtendedPrefix, StringComparison.Ordinal)) return path;

            var full = Path.GetFullPath(path);
            if (full.StartsWith(@"\\", StringComparison.Ordinal)) return ExtendedUncPrefix + full.Substring(2);

            return ExtendedPrefix + full;
        }

        private static void CleanExtended(string dir)
        {
            foreach (var file in Directory.GetFiles(dir))
            {
                DeleteFile(file);
            }

            foreach (var sub in Directory.GetDirectories(dir))
            {
                DeleteDirectory(sub);
            }
        }

        private static void DeleteDirectory(string dir)
        {
            var attributes = File.GetAttributes(dir);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                // Junction / directory symlink: remove only the link itself.
                ClearReadOnly(dir, attributes);
                Directory.Delete(dir, false);
                return;
            }

            CleanExtended(dir);
            ClearReadOnly(dir, attributes);
            Directory.Delete(dir, false);
        }

        private static void DeleteFile(string file)
        {
            // File symlinks / hard links: File.Delete removes the link, not the target.
            ClearReadOnly(file, File.GetAttributes(file));
            File.Delete(file);
        }

        private static void ClearReadOnly(string path, FileAttributes attributes)
        {
            if ((attributes & FileAttributes.ReadOnly) != 0)
            {
                File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
            }
        }
    }
}
