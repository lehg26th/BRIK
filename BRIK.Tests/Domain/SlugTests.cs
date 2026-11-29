using BRIK.Domain.Common;
using BRIK.Domain.ValueObjects;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Domain
{
    public class SlugTests
    {
        [Theory]
        [InlineData("two-sum", "two-sum")]
        [InlineData("  Two-Sum  ", "two-sum")]
        [InlineData("ABC123", "abc123")]
        [InlineData("a", "a")]
        [InlineData("0", "0")]
        [InlineData("a-b-c", "a-b-c")]
        public void Create_ValidInput_NormalizesTrimAndLowercase(string raw, string expected)
        {
            Assert.Equal(expected, Slug.Create(raw).Value);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("-abc")]
        [InlineData("abc-")]
        [InlineData("a--b")]
        [InlineData("-")]
        [InlineData("a b")]
        [InlineData("a_b")]
        [InlineData("a.b")]
        [InlineData("a/b")]
        [InlineData("ábc")]
        [InlineData("aé")]
        public void Create_InvalidInput_ThrowsSlugInvalid(string raw)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SlugInvalid, () => Slug.Create(raw));
        }

        [Fact]
        public void Create_Exactly100Chars_Succeeds()
        {
            Assert.Equal(100, Slug.Create(new string('a', 100)).Value.Length);
        }

        [Fact]
        public void Create_101Chars_ThrowsSlugInvalid()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SlugInvalid, () => Slug.Create(new string('a', 101)));
        }

        [Fact]
        public void TryCreate_Invalid_ReturnsFalseAndNull()
        {
            Slug slug;
            Assert.False(Slug.TryCreate("bad slug", out slug));
            Assert.Null(slug);
        }

        [Fact]
        public void TryCreate_Valid_ReturnsTrue()
        {
            Slug slug;
            Assert.True(Slug.TryCreate("Ok-Slug", out slug));
            Assert.Equal("ok-slug", slug.Value);
        }

        [Fact]
        public void Equals_SameValueDifferentCase_AreEqualWithSameHash()
        {
            var a = Slug.Create("two-sum");
            var b = Slug.Create("TWO-SUM");
            Assert.True(a.Equals(b));
            Assert.True(a == b);
            Assert.False(a != b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void Equals_DifferentValue_NotEqual()
        {
            Assert.NotEqual(Slug.Create("a"), Slug.Create("b"));
            Assert.True(Slug.Create("a") != Slug.Create("b"));
        }

        [Fact]
        public void Equals_Null_IsFalse()
        {
            var a = Slug.Create("a");
            Assert.False(a.Equals((Slug)null));
            Assert.False(a == null);
            Assert.True((Slug)null == null);
        }

        [Fact]
        public void ToString_ReturnsValue()
        {
            Assert.Equal("two-sum", Slug.Create("Two-Sum").ToString());
        }
    }
}
