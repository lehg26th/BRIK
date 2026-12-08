using BRIK.Application.Accounts;
using Xunit;

namespace BRIK.Tests.Application.Accounts
{
    public sealed class ReturnUrlPolicyTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("/\t/evil.com")]
        [InlineData("/%09/evil.com")]
        [InlineData("/%2509/evil.com")]
        [InlineData("/%5Cevil.com")]
        [InlineData("/%2F/evil.com")]
        [InlineData("//evil.com")]
        [InlineData("/\\evil.com")]
        [InlineData("https://evil.com")]
        [InlineData("javascript:alert(1)")]
        [InlineData("/javascript:alert(1)")]
        [InlineData("evil.com")]
        [InlineData("/ /x")]
        [InlineData("/%0d%0aSet-Cookie:x")]
        [InlineData("/%2525252525252541")]
        public void ToSafeLocalUrl_WithUnsafeInput_ReturnsFallback(string input)
        {
            Assert.Equal("~/", ReturnUrlPolicy.ToSafeLocalUrl(input));
            Assert.Equal(ReturnUrlPolicy.FallbackUrl, ReturnUrlPolicy.ToSafeLocalUrl(input));
        }

        [Theory]
        [InlineData("/Problems/Detail.aspx?slug=a", "/Problems/Detail.aspx?slug=a")]
        [InlineData("  /Leaderboard.aspx  ", "/Leaderboard.aspx")]
        [InlineData("/Problems/?tag=dynamic-programming#top", "/Problems/?tag=dynamic-programming#top")]
        [InlineData("/Account/Profile.aspx#submissions", "/Account/Profile.aspx#submissions")]
        [InlineData("/Problems/?q=a:b", "/Problems/?q=a:b")]
        [InlineData("/", "/")]
        public void ToSafeLocalUrl_WithLocalPath_ReturnsTrimmedOriginal(string input, string expected)
        {
            Assert.Equal(expected, ReturnUrlPolicy.ToSafeLocalUrl(input));
        }

        [Theory]
        [InlineData("/Admin")]
        [InlineData("/admin/")]
        [InlineData("/Admin/Users.aspx")]
        [InlineData("/%41dmin/x")]
        [InlineData("/%2541dmin/x")]
        [InlineData("/x/../Admin/Users.aspx")]
        [InlineData("/ADMIN?x=1")]
        public void IsAdminPath_WithAdminTarget_ReturnsTrue(string input)
        {
            Assert.True(ReturnUrlPolicy.IsAdminPath(input));
        }

        [Theory]
        [InlineData("/Administrator")]
        [InlineData("/Problems/?r=/Admin")]
        [InlineData("/")]
        [InlineData(null)]
        [InlineData("https://evil.com/Admin")]
        public void IsAdminPath_WithNonAdminTarget_ReturnsFalse(string input)
        {
            Assert.False(ReturnUrlPolicy.IsAdminPath(input));
        }
    }
}
