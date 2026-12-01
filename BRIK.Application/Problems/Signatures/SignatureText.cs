using System.Text;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>
    /// Formatting helpers for error messages. User text echoed in a message is shortened so a
    /// 2000-character value cannot flood the form (messages are HTML-encoded on display anyway).
    /// </summary>
    internal static class SignatureText
    {
        private const int MaxEchoLength = 40;

        /// <summary>
        /// At most 40 characters, then "…". Every character outside printable ASCII (0x20–0x7E) becomes '?'
        /// (control, bidi/format characters, non-Latin letters...), so the echo is always one plain line.
        /// A surrogate pair counts as one character and is never cut in half.
        /// </summary>
        internal static string Shorten(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var sb = new StringBuilder();
            var shown = 0;
            var i = 0;
            while (i < value.Length && shown < MaxEchoLength)
            {
                var c = value[i];
                var width = char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]) ? 2 : 1;
                sb.Append(c >= 0x20 && c <= 0x7E ? c : '?');
                i += width;
                shown++;
            }

            if (i < value.Length) sb.Append('…');
            return sb.ToString();
        }
    }
}
