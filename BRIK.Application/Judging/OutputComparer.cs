using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using BRIK.Application.Problems.Signatures;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Decides whether a program's stdout matches a test's ExpectedOutput (pure functions, no state).
    /// <list type="bullet">
    /// <item>BR-23 <see cref="Normalize"/>: <c>\r\n</c>/<c>\r</c> → <c>\n</c>, trailing spaces/tabs of every
    /// line removed, trailing empty lines removed, leading whitespace kept.</item>
    /// <item>Q-32 (decided 2026-12-04): when the return type is <c>double</c>, both texts are parsed as JSON
    /// numbers and match when |a − b| ≤ 1e-6 · max(1, |b|) (b = expected). A text that is not exactly one
    /// finite JSON number (NaN, Infinity, "1,5", two lines...) never matches.</item>
    /// <item>Every other type: ordinal string equality after <see cref="Normalize"/> (the driver prints
    /// compact JSON, BR-25 requires ExpectedOutput in compact form).</item>
    /// </list>
    /// </summary>
    public static class OutputComparer
    {
        /// <summary>Q-32: relative tolerance, absolute for |expected| &lt; 1.</summary>
        public const double DoubleTolerance = 1e-6;

        // RFC 8259 number. \z, not $: "$" would also accept a final "\n".
        private static readonly Regex JsonNumber = new Regex(
            @"^-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant);

        private static readonly char[] JsonWhitespace = { ' ', '\t', '\r', '\n' };

        /// <summary>BR-23. Null is treated as empty. Never returns null.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var lines = new List<string>(text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'));
            for (var i = 0; i < lines.Count; i++)
            {
                lines[i] = lines[i].TrimEnd(' ', '\t');
            }

            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return string.Join("\n", lines);
        }

        /// <param name="actual">Program stdout (null = empty).</param>
        /// <param name="expected">Test case ExpectedOutput (null = empty).</param>
        /// <param name="returnType">The signature's <c>returns</c> type (BR-24).</param>
        public static bool Matches(string actual, string expected, SignatureType returnType)
        {
            var a = Normalize(actual);
            var e = Normalize(expected);

            if (returnType != SignatureType.Double) return string.Equals(a, e, StringComparison.Ordinal);

            double actualValue;
            double expectedValue;
            if (!TryParseJsonNumber(a, out actualValue) || !TryParseJsonNumber(e, out expectedValue)) return false;

            return AreClose(actualValue, expectedValue);
        }

        /// <summary>|actual − expected| ≤ 1e-6 · max(1, |expected|).</summary>
        internal static bool AreClose(double actual, double expected)
        {
            if (actual == expected) return true;
            return Math.Abs(actual - expected) <= DoubleTolerance * Math.Max(1.0, Math.Abs(expected));
        }

        /// <summary>
        /// Exactly one finite RFC 8259 number, JSON whitespace allowed around it (as for any JSON value).
        /// Rejects NaN/Infinity, a leading '+', '.5', '1.', hex, thousands separators and overflow (1e400).
        /// </summary>
        internal static bool TryParseJsonNumber(string text, out double value)
        {
            value = 0;
            if (text == null) return false;

            var trimmed = text.Trim(JsonWhitespace);
            if (!JsonNumber.IsMatch(trimmed)) return false;

            // .NET Framework returns false on overflow, newer runtimes return infinity: reject both.
            const NumberStyles Styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
            if (!double.TryParse(trimmed, Styles, CultureInfo.InvariantCulture, out value)) return false;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
