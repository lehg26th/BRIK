using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using Xunit;

namespace BRIK.Tests.Application.Judging
{
    public class OutputComparerTests
    {
        // ---------- BR-23 Normalize ----------
        [Theory]
        [InlineData(null, "")]
        [InlineData("", "")]
        [InlineData("   \n\t\n", "")]
        [InlineData("a\r\nb\r\n", "a\nb")]
        [InlineData("a\rb\r", "a\nb")]
        [InlineData("a  \t\nb \t \n", "a\nb")]
        [InlineData("a\n\n\n", "a")]
        [InlineData("  a\n\tb", "  a\n\tb")]
        [InlineData("a\n\nb", "a\n\nb")]
        [InlineData("a\n  \nb", "a\n\nb")]
        [InlineData("[0,1]\n", "[0,1]")]
        public void Normalize_AppliesBr23(string input, string expected)
        {
            Assert.Equal(expected, OutputComparer.Normalize(input));
        }

        // ---------- double (Q-32) ----------
        [Theory]
        [InlineData("0.30000000000000004", "0.3")]
        [InlineData("1", "1.0")]
        [InlineData("3E+20", "3e20")]
        [InlineData("0.000001", "0")]          // exactly 1e-6 absolute
        [InlineData("-0.000001", "0")]
        [InlineData("0.333333", "0.3333333333333333")]
        [InlineData("1000.0009", "1000")]      // |b| = 1000: tolerance 1e-3
        [InlineData("1000.001", "1000")]       // exactly at the relative bound (1e-6 * 1000)
        [InlineData("1e20", "1.0000000000000001e20")]
        [InlineData("0.3\r\n", "0.3\n")]
        [InlineData(" 0.3 ", "0.3")]
        [InlineData("-0", "0")]
        public void Matches_Double_Close_ReturnsTrue(string actual, string expected)
        {
            Assert.True(OutputComparer.Matches(actual, expected, SignatureType.Double));
        }

        [Theory]
        [InlineData("0.31", "0.3")]
        [InlineData("0.000002", "0")]          // 2e-6 off, |b| < 1
        [InlineData("1000.002", "1000")]       // above relative bound
        [InlineData("1", "2")]
        public void Matches_Double_Far_ReturnsFalse(string actual, string expected)
        {
            Assert.False(OutputComparer.Matches(actual, expected, SignatureType.Double));
        }

        [Theory]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("-Infinity")]
        [InlineData("1e400")]
        [InlineData("+1")]
        [InlineData(".5")]
        [InlineData("1.")]
        [InlineData("1,5")]
        [InlineData("1\n2")]
        [InlineData("abc")]
        [InlineData("0x10")]
        [InlineData("01")]
        [InlineData("")]
        public void Matches_Double_InvalidActual_ReturnsFalse(string actual)
        {
            Assert.False(OutputComparer.Matches(actual, "1", SignatureType.Double));
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("NaN")]
        [InlineData("1e400")]
        [InlineData("1\n2")]
        [InlineData("")]
        public void Matches_Double_GarbageExpected_ReturnsFalse(string expected)
        {
            Assert.False(OutputComparer.Matches("1", expected, SignatureType.Double));
        }

        [Fact]
        public void Matches_Double_GarbageOnBothSides_StillFalse()
        {
            Assert.False(OutputComparer.Matches("NaN", "NaN", SignatureType.Double));
            Assert.False(OutputComparer.Matches("abc", "abc", SignatureType.Double));
        }

        [Fact]
        public void Matches_Double_ToleranceScalesWithExpected()
        {
            Assert.True(OutputComparer.Matches("1000000.5", "1000000", SignatureType.Double));
            Assert.False(OutputComparer.Matches("1000000.5", "1", SignatureType.Double));
        }

        [Fact]
        public void AreClose_IsRelativeToExpected()
        {
            Assert.True(OutputComparer.AreClose(0.0000009, 0.0));
            Assert.False(OutputComparer.AreClose(0.0000011, 0.0));
            Assert.True(OutputComparer.AreClose(1e9 + 999, 1e9));
            Assert.False(OutputComparer.AreClose(1e9 + 1001, 1e9));
            Assert.Equal(1e-6, OutputComparer.DoubleTolerance);
        }

        [Theory]
        [InlineData("0", 0.0)]
        [InlineData("-1.5e2", -150.0)]
        [InlineData(" 7 ", 7.0)]
        public void TryParseJsonNumber_Valid(string text, double expected)
        {
            double v;
            Assert.True(OutputComparer.TryParseJsonNumber(text, out v));
            Assert.Equal(expected, v);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("1e400")]
        [InlineData("+1")]
        [InlineData("NaN")]
        [InlineData("1 2")]
        public void TryParseJsonNumber_Invalid(string text)
        {
            double v;
            Assert.False(OutputComparer.TryParseJsonNumber(text, out v));
        }

        // ---------- every other type: ordinal after Normalize ----------
        [Fact]
        public void Matches_IntArray_SpacingMatters()
        {
            Assert.False(OutputComparer.Matches("[0, 1]", "[0,1]", SignatureType.IntArray));
            Assert.True(OutputComparer.Matches("[0,1]", "[0,1]", SignatureType.IntArray));
        }

        [Fact]
        public void Matches_String_OneIsNotOnePointZero()
        {
            Assert.False(OutputComparer.Matches("\"1\"", "\"1.0\"", SignatureType.String));
            Assert.True(OutputComparer.Matches("\"1\"", "\"1\"", SignatureType.String));
        }

        [Fact]
        public void Matches_Int_IsNotNumeric()
        {
            Assert.False(OutputComparer.Matches("1", "1.0", SignatureType.Int));
            Assert.False(OutputComparer.Matches("1", "2", SignatureType.Long));
        }

        [Theory]
        [InlineData("[0,1]\n", "[0,1]")]
        [InlineData("[0,1]\r\n", "[0,1]\n")]
        [InlineData("[0,1]  \r\n\r\n", "[0,1]")]
        [InlineData(null, "")]
        [InlineData("true", "true\n")]
        public void Matches_TrailingWhitespaceAndLineEndings_Ignored(string actual, string expected)
        {
            Assert.True(OutputComparer.Matches(actual, expected, SignatureType.IntArray));
        }

        [Fact]
        public void Matches_CaseSensitive_ForBool()
        {
            Assert.False(OutputComparer.Matches("True", "true", SignatureType.Bool));
        }

        [Fact]
        public void Matches_LeadingWhitespaceIsKept()
        {
            Assert.False(OutputComparer.Matches(" 1", "1", SignatureType.Int));
        }
    }
}
