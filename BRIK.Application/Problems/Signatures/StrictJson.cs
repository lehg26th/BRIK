using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>
    /// The single place that decides what "valid JSON" means for signatures and test cases: strict RFC 8259.
    /// <para>
    /// Newtonsoft.Json's reader is lenient (verified with 13.0.3): it accepts single-quoted and unquoted
    /// strings/keys, comments, NaN/Infinity, <c>undefined</c>, <c>new Date(1)</c>, hex (<c>0x1F</c>) and
    /// octal/leading-zero numbers (<c>012</c>), <c>.5</c>, <c>1.</c>, trailing commas, empty array slots
    /// (<c>[1,,2]</c>), unterminated arrays (<c>[1</c>), raw control characters inside strings and
    /// non-JSON whitespace (U+00A0). Most of these cannot be seen from its tokens, so the text is first
    /// checked by a small hand-written RFC 8259 scanner; only then is it loaded by Newtonsoft
    /// (<see cref="DateParseHandling.None"/>, <see cref="FloatParseHandling.Double"/>) to get typed values.
    /// </para>
    /// Extra rules on top of RFC 8259 (I-JSON, RFC 7493): duplicate object keys and unpaired UTF-16
    /// surrogates are rejected; nesting is limited to <see cref="MaxDepth"/>.
    /// </summary>
    internal static class StrictJson
    {
        /// <summary>Signatures need depth 3 (object → params array → param object); test values need 1.</summary>
        internal const int MaxDepth = 8;

        /// <summary>
        /// Parses exactly one JSON value. JSON whitespace (space, tab, CR, LF) is allowed before and after it.
        /// On failure <paramref name="error"/> is a Vietnamese description (without a trailing period).
        /// </summary>
        internal static bool TryParse(string text, out JToken value, out string error)
        {
            value = null;
            if (text == null)
            {
                error = "không có dữ liệu";
                return false;
            }

            var scanner = new Scanner(text);
            if (!scanner.ScanDocument(out error))
            {
                return false;
            }

            try
            {
                using (var reader = new JsonTextReader(new StringReader(text)))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    reader.FloatParseHandling = FloatParseHandling.Double;
                    reader.MaxDepth = MaxDepth;

                    var settings = new JsonLoadSettings
                    {
                        CommentHandling = CommentHandling.Load,
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                        LineInfoHandling = LineInfoHandling.Ignore
                    };

                    value = JToken.ReadFrom(reader, settings);

                    // The scanner already guarantees a single value; this is defence in depth.
                    if (reader.Read())
                    {
                        value = null;
                        error = "có nội dung thừa sau giá trị JSON";
                        return false;
                    }
                }
            }
            catch (JsonException)
            {
                // The grammar is already valid here; the known cause is a number Newtonsoft cannot represent
                // (e.g. 1e400), but the message stays neutral so it is never misleading.
                value = null;
                error = "giá trị JSON không hợp lệ";
                return false;
            }

            if (ContainsLenientToken(value))
            {
                value = null;
                error = "không phải JSON chuẩn";
                return false;
            }

            error = null;
            return true;
        }

        /// <summary>Defence in depth: tokens that only Newtonsoft's lenient mode can produce.</summary>
        private static bool ContainsLenientToken(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Comment:
                case JTokenType.Undefined:
                case JTokenType.Constructor:
                case JTokenType.Raw:
                case JTokenType.Date:
                case JTokenType.Bytes:
                case JTokenType.Guid:
                case JTokenType.Uri:
                case JTokenType.TimeSpan:
                    return true;
                case JTokenType.Float:
                    var d = token.Value<double>();
                    return double.IsNaN(d) || double.IsInfinity(d);
                case JTokenType.Object:
                case JTokenType.Array:
                case JTokenType.Property:
                    foreach (var child in token.Children())
                    {
                        if (ContainsLenientToken(child)) return true;
                    }
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>RFC 8259 recognizer (no values produced). Recursion is bounded by <see cref="MaxDepth"/>.</summary>
        private sealed class Scanner
        {
            private readonly string _text;
            private int _pos;
            private string _error;

            public Scanner(string text)
            {
                _text = text;
            }

            public bool ScanDocument(out string error)
            {
                SkipWhitespace();
                if (AtEnd)
                {
                    error = "trống, cần một giá trị JSON";
                    return false;
                }

                if (ScanValue(1))
                {
                    SkipWhitespace();
                    if (!AtEnd)
                    {
                        Fail("có nội dung thừa sau giá trị JSON");
                    }
                }

                error = _error;
                return _error == null;
            }

            private bool AtEnd
            {
                get { return _pos >= _text.Length; }
            }

            private char Current
            {
                get { return _text[_pos]; }
            }

            private bool Fail(string message)
            {
                if (_error == null)
                {
                    _error = message + " (vị trí " + (_pos + 1).ToString(CultureInfo.InvariantCulture) + ")";
                }
                return false;
            }

            private bool FailUnexpected(string expected)
            {
                if (AtEnd) return Fail("dữ liệu kết thúc đột ngột, " + expected);
                return Fail("ký tự '" + Describe(Current) + "' không hợp lệ, " + expected);
            }

            private static string Describe(char c)
            {
                // Only printable ASCII is echoed as-is; everything else (control, U+00A0, BOM U+FEFF,
                // surrogates, format characters) is shown as a code point.
                if (c < 0x20 || c > 0x7E || c == ' ')
                {
                    return "U+" + ((int)c).ToString("X4", CultureInfo.InvariantCulture);
                }
                return c.ToString();
            }

            /// <summary>RFC 8259 whitespace only: space, tab, LF, CR (not U+00A0, not BOM).</summary>
            private void SkipWhitespace()
            {
                while (!AtEnd)
                {
                    var c = Current;
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r') _pos++;
                    else break;
                }
            }

            private bool ScanValue(int depth)
            {
                if (depth > MaxDepth) return Fail("lồng nhau quá " + MaxDepth.ToString(CultureInfo.InvariantCulture) + " cấp");
                if (AtEnd) return FailUnexpected("cần một giá trị JSON");

                var c = Current;
                switch (c)
                {
                    case '{':
                        return ScanObject(depth);
                    case '[':
                        return ScanArray(depth);
                    case '"':
                        string ignored;
                        return ScanString(out ignored);
                    case 't':
                        return ScanLiteral("true");
                    case 'f':
                        return ScanLiteral("false");
                    case 'n':
                        return ScanLiteral("null");
                    case '\'':
                        return Fail("chuỗi phải dùng nháy kép (\"), không dùng nháy đơn");
                    case '/':
                        return Fail("JSON không cho phép comment");
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ScanNumber();
                        return FailUnexpected("cần một giá trị JSON");
                }
            }

            private bool ScanObject(int depth)
            {
                _pos++; // '{'
                var keys = new HashSet<string>(StringComparer.Ordinal);
                SkipWhitespace();
                if (!AtEnd && Current == '}')
                {
                    _pos++;
                    return true;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || Current != '"')
                    {
                        if (!AtEnd && Current == '\'') return Fail("khóa phải dùng nháy kép (\"), không dùng nháy đơn");
                        if (!AtEnd && Current == '}') return Fail("có dấu phẩy thừa trước '}'");
                        return FailUnexpected("cần khóa trong nháy kép");
                    }

                    var keyStart = _pos;
                    string key;
                    if (!ScanString(out key)) return false;
                    if (!keys.Add(key))
                    {
                        _pos = keyStart;
                        return Fail("khóa \"" + SignatureText.Shorten(key) + "\" bị lặp");
                    }

                    SkipWhitespace();
                    if (AtEnd || Current != ':') return FailUnexpected("cần dấu ':' sau khóa");
                    _pos++;
                    SkipWhitespace();
                    if (!ScanValue(depth + 1)) return false;
                    SkipWhitespace();

                    if (AtEnd) return FailUnexpected("cần ',' hoặc '}'");
                    if (Current == ',')
                    {
                        _pos++;
                        continue;
                    }
                    if (Current == '}')
                    {
                        _pos++;
                        return true;
                    }
                    return FailUnexpected("cần ',' hoặc '}'");
                }
            }

            private bool ScanArray(int depth)
            {
                _pos++; // '['
                SkipWhitespace();
                if (!AtEnd && Current == ']')
                {
                    _pos++;
                    return true;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (!AtEnd && Current == ']') return Fail("có dấu phẩy thừa trước ']'");
                    if (!AtEnd && Current == ',') return Fail("thiếu phần tử giữa hai dấu phẩy");
                    if (!ScanValue(depth + 1)) return false;
                    SkipWhitespace();

                    if (AtEnd) return FailUnexpected("cần ',' hoặc ']'");
                    if (Current == ',')
                    {
                        _pos++;
                        continue;
                    }
                    if (Current == ']')
                    {
                        _pos++;
                        return true;
                    }
                    return FailUnexpected("cần ',' hoặc ']'");
                }
            }

            private bool ScanLiteral(string literal)
            {
                if (string.CompareOrdinal(_text, _pos, literal, 0, literal.Length) == 0)
                {
                    var end = _pos + literal.Length;
                    // "trueX" is not a literal; the following character is checked by the caller's
                    // structural rules (',' ']' '}' whitespace or end), which report it as unexpected.
                    _pos = end;
                    return true;
                }
                return FailUnexpected("cần một giá trị JSON");
            }

            /// <summary>number = [ "-" ] int [ frac ] [ exp ]; int = "0" / digit1-9 *DIGIT.</summary>
            private bool ScanNumber()
            {
                if (Current == '-') _pos++;

                if (AtEnd || !IsDigit(Current)) return FailUnexpected("cần chữ số");
                if (Current == '0')
                {
                    _pos++;
                    if (!AtEnd && IsDigit(Current)) return Fail("số không được có chữ số 0 ở đầu");
                    if (!AtEnd && (Current == 'x' || Current == 'X')) return Fail("JSON không cho phép số hệ 16");
                }
                else
                {
                    while (!AtEnd && IsDigit(Current)) _pos++;
                }

                if (!AtEnd && Current == '.')
                {
                    _pos++;
                    if (AtEnd || !IsDigit(Current)) return FailUnexpected("cần chữ số sau dấu '.'");
                    while (!AtEnd && IsDigit(Current)) _pos++;
                }

                if (!AtEnd && (Current == 'e' || Current == 'E'))
                {
                    _pos++;
                    if (!AtEnd && (Current == '+' || Current == '-')) _pos++;
                    if (AtEnd || !IsDigit(Current)) return FailUnexpected("cần chữ số ở phần mũ");
                    while (!AtEnd && IsDigit(Current)) _pos++;
                }

                return true;
            }

            private static bool IsDigit(char c)
            {
                return c >= '0' && c <= '9';
            }

            private static bool IsHex(char c)
            {
                return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
            }

            /// <summary>
            /// Double-quoted string; control characters must be escaped; only the 8 RFC escapes and \uXXXX;
            /// surrogates (raw or escaped) must form a valid pair.
            /// </summary>
            private bool ScanString(out string decoded)
            {
                decoded = null;
                _pos++; // opening quote
                var sb = new System.Text.StringBuilder();

                while (true)
                {
                    if (AtEnd) return Fail("chuỗi thiếu dấu nháy kép đóng");
                    var c = Current;

                    if (c == '"')
                    {
                        _pos++;
                        break;
                    }

                    if (c < 0x20) return Fail("ký tự điều khiển U+" + ((int)c).ToString("X4", CultureInfo.InvariantCulture) + " trong chuỗi phải được escape");

                    if (c == '\\')
                    {
                        _pos++;
                        if (AtEnd) return Fail("chuỗi thiếu dấu nháy kép đóng");
                        var e = Current;
                        switch (e)
                        {
                            case '"': sb.Append('"'); _pos++; break;
                            case '\\': sb.Append('\\'); _pos++; break;
                            case '/': sb.Append('/'); _pos++; break;
                            case 'b': sb.Append('\b'); _pos++; break;
                            case 'f': sb.Append('\f'); _pos++; break;
                            case 'n': sb.Append('\n'); _pos++; break;
                            case 'r': sb.Append('\r'); _pos++; break;
                            case 't': sb.Append('\t'); _pos++; break;
                            case 'u':
                                _pos++;
                                char unit;
                                if (!ScanHex4(out unit)) return false;
                                sb.Append(unit);
                                break;
                            default:
                                return Fail("chuỗi có escape '\\" + Describe(e) + "' không hợp lệ");
                        }
                        continue;
                    }

                    sb.Append(c);
                    _pos++;
                }

                decoded = sb.ToString();
                if (!HasValidSurrogates(decoded))
                {
                    _pos--; // point at the closing quote of the offending string
                    return Fail("chuỗi chứa ký tự Unicode không hợp lệ (surrogate đơn lẻ)");
                }
                return true;
            }

            private bool ScanHex4(out char unit)
            {
                unit = '\0';
                if (_pos + 4 > _text.Length) return Fail("escape \\u cần đúng 4 chữ số hệ 16");
                var value = 0;
                for (var i = 0; i < 4; i++)
                {
                    var h = _text[_pos + i];
                    if (!IsHex(h)) return Fail("escape \\u cần đúng 4 chữ số hệ 16");
                    value = (value * 16) + Convert.ToInt32(h.ToString(), 16);
                }
                _pos += 4;
                unit = (char)value;
                return true;
            }

            private static bool HasValidSurrogates(string s)
            {
                for (var i = 0; i < s.Length; i++)
                {
                    if (char.IsHighSurrogate(s[i]))
                    {
                        if (i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1])) return false;
                        i++;
                    }
                    else if (char.IsLowSurrogate(s[i]))
                    {
                        return false;
                    }
                }
                return true;
            }
        }
    }
}
