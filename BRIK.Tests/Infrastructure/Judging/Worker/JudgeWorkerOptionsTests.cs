using System;
using System.Collections.Specialized;
using System.Configuration;
using BRIK.Infrastructure.Judging;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Worker
{
    public class JudgeWorkerOptionsTests
    {
        private static NameValueCollection Settings(string value)
        {
            var s = new NameValueCollection();
            if (value != null) s["Judge:PollIntervalMs"] = value;
            return s;
        }

        [Fact]
        public void FromAppSettings_MissingKey_UsesDefault1000()
        {
            Assert.Equal(1000, JudgeWorkerOptions.FromAppSettings(Settings(null)).PollIntervalMs);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void FromAppSettings_BlankValue_UsesDefault(string raw)
        {
            Assert.Equal(JudgeWorkerOptions.DefaultPollIntervalMs, JudgeWorkerOptions.FromAppSettings(Settings(raw)).PollIntervalMs);
        }

        [Theory]
        [InlineData("100", 100)]
        [InlineData("60000", 60000)]
        [InlineData("1000", 1000)]
        [InlineData(" 250 ", 250)]
        public void FromAppSettings_ValidValues_AreAccepted(string raw, int expected)
        {
            Assert.Equal(expected, JudgeWorkerOptions.FromAppSettings(Settings(raw)).PollIntervalMs);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("99")]
        [InlineData("60001")]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("1.5")]
        [InlineData("99999999999")]
        public void FromAppSettings_InvalidValues_ThrowConfigurationErrors(string raw)
        {
            Assert.Throws<ConfigurationErrorsException>(() => JudgeWorkerOptions.FromAppSettings(Settings(raw)));
        }

        [Fact]
        public void FromAppSettings_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => JudgeWorkerOptions.FromAppSettings(null));
        }

        // ---------- BackoffFor (NF-18) ----------

        [Fact]
        public void MaxBackoffMs_Is30000()
        {
            Assert.Equal(30000, JudgeWorkerOptions.MaxBackoffMs);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void BackoffFor_NonPositiveFailures_ReturnsPollInterval(int n)
        {
            Assert.Equal(1000, new JudgeWorkerOptions(1000).BackoffFor(n));
        }

        [Theory]
        [InlineData(1, 1000)]
        [InlineData(2, 2000)]
        [InlineData(3, 4000)]
        [InlineData(4, 8000)]
        [InlineData(5, 16000)]
        [InlineData(6, 30000)]
        [InlineData(7, 30000)]
        [InlineData(17, 30000)]
        [InlineData(18, 30000)]
        [InlineData(int.MaxValue, 30000)]
        public void BackoffFor_Poll1000_DoublesThenCaps(int n, int expected)
        {
            Assert.Equal(expected, new JudgeWorkerOptions(1000).BackoffFor(n));
        }

        [Theory]
        [InlineData(1, 100)]
        [InlineData(2, 200)]
        [InlineData(9, 25600)]
        [InlineData(10, 30000)]
        [InlineData(int.MaxValue, 30000)]
        public void BackoffFor_Poll100_DoublesThenCaps(int n, int expected)
        {
            Assert.Equal(expected, new JudgeWorkerOptions(100).BackoffFor(n));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(17)]
        [InlineData(int.MaxValue)]
        public void BackoffFor_Poll60000_IsCappedAtMaxBackoff(int n)
        {
            // Current behaviour, worth noting: the cap (30000) is BELOW the poll interval (60000),
            // so after a failure the worker retries sooner than a normal poll. n <= 0 still returns the poll interval.
            var options = new JudgeWorkerOptions(60000);

            Assert.Equal(30000, options.BackoffFor(n));
            Assert.Equal(60000, options.BackoffFor(0));
        }

        [Theory]
        [InlineData(100)]
        [InlineData(1000)]
        [InlineData(60000)]
        public void BackoffFor_NeverDecreasesAsFailuresGrow_AndNeverExceedsCap(int poll)
        {
            var options = new JudgeWorkerOptions(poll);
            var previous = 0;
            for (var n = 1; n <= 40; n++)
            {
                var value = options.BackoffFor(n);
                Assert.True(value >= previous, "n=" + n);
                Assert.True(value > 0 && value <= JudgeWorkerOptions.MaxBackoffMs, "n=" + n);
                previous = value;
            }
        }

        [Theory]
        [InlineData(99)]
        [InlineData(60001)]
        public void Constructor_OutOfRange_Throws(int ms)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new JudgeWorkerOptions(ms));
        }
    }
}
