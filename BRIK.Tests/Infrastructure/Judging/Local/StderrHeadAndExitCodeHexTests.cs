using BRIK.Application.Judging;
using BRIK.Infrastructure.Judging;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Local
{
    public class StderrHeadAndExitCodeHexTests
    {
        private const string SlotPath = @"C:\brik-judge\slots\0";
        private const string RootPath = @"C:\brik-judge";

        private static string Head(string stderr, int max = LocalSandboxSession.MaxDiagnosticStderrLength)
        {
            return LocalSandboxSession.StderrHead(stderr, SlotPath, RootPath, max);
        }

        [Fact]
        public void MaxDiagnosticStderrLength_Is300()
        {
            Assert.Equal(300, LocalSandboxSession.MaxDiagnosticStderrLength);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  \r\n  ")]
        public void StderrHead_NullOrBlank_ReturnsEmptyMarker(string stderr)
        {
            Assert.Equal("(empty)", Head(stderr));
        }

        [Fact]
        public void StderrHead_LongStderr_IsCutToMaxLength()
        {
            var head = Head(new string('a', 5000));
            Assert.True(head.Length <= LocalSandboxSession.MaxDiagnosticStderrLength);
            Assert.Equal(300, head.Length);
        }

        [Fact]
        public void StderrHead_ShortStderr_IsKeptAsIs()
        {
            Assert.Equal("boom", Head("boom"));
        }

        [Fact]
        public void StderrHead_RemovesSlotAndJudgeRootPaths()
        {
            var head = Head(@"C:\brik-judge\slots\0\main.exe failed; see C:\brik-judge\roslyn\csc.exe");
            Assert.DoesNotContain("brik-judge", head, System.StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("slots", head, System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void StderrHead_MultiLine_IsOneLine_NoLogInjection()
        {
            var head = Head("line1\r\nFAKE LOG ENTRY\nline3\rline4");
            Assert.DoesNotContain("\r", head);
            Assert.DoesNotContain("\n", head);
            Assert.Contains("line1", head);
            Assert.Contains("FAKE LOG ENTRY", head);
            Assert.Contains("line4", head);
        }

        [Theory]
        [InlineData(-1073741502, "0xC0000142")]
        [InlineData(-1073741515, "0xC0000135")]
        [InlineData(-1073741701, "0xC000007B")]
        [InlineData(-1073741819, "0xC0000005")]
        [InlineData(0, "0x00000000")]
        [InlineData(1, "0x00000001")]
        [InlineData(255, "0x000000FF")]
        public void ToHex_FormatsAsEightDigitUpperHex(int exitCode, string expected)
        {
            Assert.Equal(expected, InfrastructureExitCodes.ToHex(exitCode));
        }

        [Fact]
        public void IsInfrastructureFailure_ListedAndUserCodes()
        {
            Assert.True(InfrastructureExitCodes.IsInfrastructureFailure(unchecked((int)0xC0000142)));
            Assert.False(InfrastructureExitCodes.IsInfrastructureFailure(unchecked((int)0xC0000005)));
            Assert.False(InfrastructureExitCodes.IsInfrastructureFailure(0));
            Assert.False(InfrastructureExitCodes.IsInfrastructureFailure(1));
        }
    }
}
