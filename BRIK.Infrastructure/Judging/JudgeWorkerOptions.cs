using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>Settings of the JudgeWorker polling loop (appSettings). Immutable and validated.</summary>
    public sealed class JudgeWorkerOptions
    {
        public const string PollIntervalKey = "Judge:PollIntervalMs";

        /// <summary>NF-06 / F-24: poll every second.</summary>
        public const int DefaultPollIntervalMs = 1000;

        public const int MinPollIntervalMs = 100;
        public const int MaxPollIntervalMs = 60000;

        public JudgeWorkerOptions(int pollIntervalMs)
        {
            if (pollIntervalMs < MinPollIntervalMs || pollIntervalMs > MaxPollIntervalMs)
                throw new ArgumentOutOfRangeException(
                    "pollIntervalMs", pollIntervalMs,
                    "Poll interval must be between " + MinPollIntervalMs + " and " + MaxPollIntervalMs + " ms.");

            PollIntervalMs = pollIntervalMs;
        }

        /// <summary>Upper bound of <see cref="BackoffFor"/> (30 s).</summary>
        public const int MaxBackoffMs = 30000;

        public int PollIntervalMs { get; private set; }

        /// <summary>
        /// Wait before retrying after <paramref name="consecutiveFailures"/> failed database calls (NF-18):
        /// poll interval × 2^(n−1), capped at <see cref="MaxBackoffMs"/>; n ≤ 0 → the poll interval.
        /// Never overflows, whatever n is.
        /// </summary>
        public int BackoffFor(int consecutiveFailures)
        {
            if (consecutiveFailures <= 0) return PollIntervalMs;

            // 2^16 × MinPollIntervalMs (100) already exceeds the cap, so a larger shift is never needed.
            var shift = Math.Min(consecutiveFailures - 1, 16);
            var value = (long)PollIntervalMs << shift;
            return (int)Math.Min(value, MaxBackoffMs);
        }

        /// <summary>Missing key → default; present but invalid → <see cref="ConfigurationErrorsException"/>.</summary>
        public static JudgeWorkerOptions FromAppSettings(NameValueCollection settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");

            var raw = settings[PollIntervalKey];
            if (string.IsNullOrWhiteSpace(raw)) return new JudgeWorkerOptions(DefaultPollIntervalMs);

            int value;
            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new ConfigurationErrorsException(
                    "Invalid judge configuration: '" + PollIntervalKey + "' must be an integer.");

            try
            {
                return new JudgeWorkerOptions(value);
            }
            catch (ArgumentException ex)
            {
                throw new ConfigurationErrorsException("Invalid judge configuration: " + ex.Message, ex);
            }
        }
    }
}
