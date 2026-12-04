using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;
using System.IO;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>Judge machine settings (appSettings Judge:*). Immutable and validated.</summary>
    internal sealed class JudgeOptions
    {
        internal const string RootKey = "Judge:Root";
        internal const string SlotsKey = "Judge:Slots";
        internal const string CompileTimeoutKey = "Judge:CompileTimeoutMs";
        internal const string ExecOverheadKey = "Judge:ExecOverheadMs";

        internal const string DefaultJudgeRoot = @"C:\brik-judge";
        internal const int DefaultSlotCount = 4;
        internal const int DefaultCompileTimeoutMs = 20000;

        /// <summary>BR-22: start-up allowance added to the problem's time limit for the wall-clock timeout.</summary>
        internal const int DefaultExecOverheadMs = 200;

        internal const int MaxSlotCount = 64;
        internal const int MinCompileTimeoutMs = 1000;
        internal const int MaxCompileTimeoutMs = 120000;
        internal const int MaxExecOverheadMs = 5000;

        public JudgeOptions(string judgeRoot, int slotCount, int compileTimeoutMs, int execOverheadMs)
        {
            if (string.IsNullOrWhiteSpace(judgeRoot))
                throw new ArgumentException("Judge root is required.", "judgeRoot");

            // Fully qualified only ("C:\x" or "\\server\share"): a relative root (or "C:x") would be resolved
            // against the worker's current directory, i.e. a toolchain path an attacker might plant.
            var trimmed = judgeRoot.Trim();
            if (!IsFullyQualified(trimmed))
                throw new ArgumentException("Judge root must be an absolute path.", "judgeRoot");

            if (slotCount <= 0 || slotCount > MaxSlotCount)
                throw new ArgumentOutOfRangeException("slotCount", slotCount, "Slot count must be between 1 and " + MaxSlotCount + ".");
            if (compileTimeoutMs < MinCompileTimeoutMs || compileTimeoutMs > MaxCompileTimeoutMs)
                throw new ArgumentOutOfRangeException(
                    "compileTimeoutMs", compileTimeoutMs,
                    "Compile timeout must be between " + MinCompileTimeoutMs + " and " + MaxCompileTimeoutMs + " ms.");
            if (execOverheadMs < 0 || execOverheadMs > MaxExecOverheadMs)
                throw new ArgumentOutOfRangeException(
                    "execOverheadMs", execOverheadMs, "Exec overhead must be between 0 and " + MaxExecOverheadMs + " ms.");

            JudgeRoot = Path.GetFullPath(trimmed).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            SlotCount = slotCount;
            CompileTimeoutMs = compileTimeoutMs;
            ExecOverheadMs = execOverheadMs;
        }

        /// <summary>Absolute, normalized, without trailing separator.</summary>
        public string JudgeRoot { get; private set; }

        public int SlotCount { get; private set; }

        public int CompileTimeoutMs { get; private set; }

        public int ExecOverheadMs { get; private set; }

        public string GetSlotDirectory(int slot)
        {
            if (slot < 0 || slot >= SlotCount) throw new ArgumentOutOfRangeException("slot", slot, "Unknown slot.");
            return Path.Combine(JudgeRoot, "slots", slot.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Missing keys fall back to the defaults; present but invalid values throw.</summary>
        /// <exception cref="ConfigurationErrorsException">A Judge:* value is not valid.</exception>
        public static JudgeOptions FromAppSettings(NameValueCollection settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");

            var root = settings[RootKey];
            try
            {
                return new JudgeOptions(
                    string.IsNullOrWhiteSpace(root) ? DefaultJudgeRoot : root,
                    ReadInt(settings, SlotsKey, DefaultSlotCount),
                    ReadInt(settings, CompileTimeoutKey, DefaultCompileTimeoutMs),
                    ReadInt(settings, ExecOverheadKey, DefaultExecOverheadMs));
            }
            catch (ArgumentException ex)
            {
                throw new ConfigurationErrorsException("Invalid judge configuration: " + ex.Message, ex);
            }
        }

        private static int ReadInt(NameValueCollection settings, string key, int defaultValue)
        {
            var raw = settings[key];
            if (string.IsNullOrWhiteSpace(raw)) return defaultValue;

            int value;
            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new ConfigurationErrorsException("Invalid judge configuration: '" + key + "' must be an integer.");

            return value;
        }

        private static bool IsFullyQualified(string path)
        {
            if (path.Length >= 3 && char.IsLetter(path[0]) && path[1] == ':' && (path[2] == '\\' || path[2] == '/'))
                return true;

            return path.StartsWith(@"\\", StringComparison.Ordinal);
        }
    }
}
