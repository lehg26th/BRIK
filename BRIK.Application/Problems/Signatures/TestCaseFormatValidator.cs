using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using BRIK.Application.Common;
using Newtonsoft.Json.Linq;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>
    /// Checks the BR-25 test case format against a parsed BR-24 signature. It only checks: the stored text
    /// is kept verbatim and never modified here.
    /// <list type="bullet">
    /// <item>Input: one JSON value per line, in <see cref="FunctionSignature.Parameters"/> order. CRLF, CR and LF
    /// are line breaks; blank lines (only spaces/tabs) at the end are ignored (same spirit as BR-23); a blank
    /// line in the middle is an error. Spaces/tabs around a value are allowed.</item>
    /// <item>Expected output: exactly one JSON value of the return type in COMPACT form (decided 2026-12): no
    /// whitespace or new line outside strings, e.g. <c>[0,1]</c> but not <c>[0, 1]</c>; only trailing
    /// whitespace/new lines are allowed (BR-23 strips them). String escapes and number spelling are not normalized.</item>
    /// <item>Each field is at most <see cref="MaxTextLength"/> characters, checked before parsing (audit M-1, NF-33).</item>
    /// <item>Types: int = JSON integer literal in Int32 (no <c>1.0</c>/<c>1e3</c>); long = integer literal in Int64;
    /// double = any finite JSON number; bool = true/false; string = JSON string; int[]/string[] = arrays
    /// (may be empty) of those. <c>null</c> is never accepted, not even as an array element.</item>
    /// </list>
    /// JSON strictness is the same as for signatures (<see cref="StrictJson"/>). Stateless and thread-safe.
    /// Q-31: not wired into any save use case yet (T30 decides).
    /// </summary>
    public sealed class TestCaseFormatValidator
    {
        /// <summary>Upper bound for Input and ExpectedOutput (matches the 1 MB request limit of NF-33).</summary>
        public const int MaxTextLength = 1000000;

        private static readonly string[] LineBreaks = { "\r\n", "\r", "\n" };

        /// <summary>Failure: <see cref="SignatureErrorCodes.TestCaseInvalidInput"/>. A null input is treated as empty.</summary>
        public Result ValidateInput(FunctionSignature signature, string input)
        {
            if (signature == null) throw new ArgumentNullException("signature");
            if (input != null && input.Length > MaxTextLength)
            {
                return InputFailure("Input dài quá " + Number(MaxTextLength) + " ký tự.");
            }

            var lines = (input ?? string.Empty).Split(LineBreaks, StringSplitOptions.None).ToList();
            while (lines.Count > 0 && IsBlank(lines[lines.Count - 1]))
            {
                lines.RemoveAt(lines.Count - 1);
            }

            // A FunctionSignature always has 1..10 parameters (BR-24), so an empty input fails the count check.
            var parameters = signature.Parameters;

            for (var i = 0; i < lines.Count; i++)
            {
                if (IsBlank(lines[i]))
                {
                    return InputFailure("Input: dòng " + Number(i + 1) + " trống, mỗi dòng phải chứa đúng một giá trị JSON.");
                }
            }

            if (lines.Count != parameters.Count)
            {
                return InputFailure(
                    "Input cần đúng " + Number(parameters.Count) + " dòng, mỗi dòng một giá trị theo thứ tự tham số ("
                    + string.Join(", ", parameters.Select(p => p.Name)) + "), hiện có " + Number(lines.Count) + " dòng.");
            }

            for (var i = 0; i < lines.Count; i++)
            {
                var parameter = parameters[i];
                var where = "Dòng " + Number(i + 1) + " (tham số '" + parameter.Name + "')";

                JToken value;
                string error;
                if (!StrictJson.TryParse(lines[i], out value, out error))
                {
                    return InputFailure(where + ": JSON không hợp lệ, " + error + ".");
                }

                error = CheckValue(value, parameter.Type);
                if (error != null) return InputFailure(where + ": " + error + ".");
            }

            return Result.Success();
        }

        /// <summary>Failure: <see cref="SignatureErrorCodes.TestCaseInvalidExpectedOutput"/>.</summary>
        public Result ValidateExpectedOutput(FunctionSignature signature, string expectedOutput)
        {
            if (signature == null) throw new ArgumentNullException("signature");

            const string Where = "Kết quả mong đợi";
            if (expectedOutput != null && expectedOutput.Length > MaxTextLength)
            {
                return ExpectedFailure(Where + " dài quá " + Number(MaxTextLength) + " ký tự.");
            }

            if (string.IsNullOrEmpty(expectedOutput) || IsJsonWhitespaceOnly(expectedOutput))
            {
                return ExpectedFailure(Where + ": chưa nhập giá trị.");
            }

            if (IsJsonWhitespace(expectedOutput[0]))
            {
                return ExpectedFailure(Where + ": không được bắt đầu bằng khoảng trắng hoặc dòng trống.");
            }

            JToken value;
            string error;
            if (!StrictJson.TryParse(expectedOutput, out value, out error))
            {
                return ExpectedFailure(Where + ": cần đúng một giá trị JSON, " + error + ".");
            }

            var spaceAt = FindWhitespaceOutsideStrings(expectedOutput);
            if (spaceAt >= 0)
            {
                return ExpectedFailure(
                    Where + ": phải viết JSON gọn, có khoảng trắng hoặc xuống dòng ở vị trí " + Number(spaceAt + 1)
                    + "; hãy viết liền không khoảng trắng, ví dụ [0,1] hoặc [\"a\",\"b\"].");
            }

            error = CheckValue(value, signature.ReturnType);
            if (error != null) return ExpectedFailure(Where + " (kiểu " + SignatureTypeNames.ToName(signature.ReturnType) + "): " + error + ".");

            return Result.Success();
        }

        /// <summary>Null when <paramref name="token"/> matches <paramref name="type"/>; otherwise a Vietnamese reason.</summary>
        private static string CheckValue(JToken token, SignatureType type)
        {
            if (token.Type == JTokenType.Null) return "không chấp nhận null";

            switch (type)
            {
                case SignatureType.Int:
                    return CheckInteger(token, int.MinValue, int.MaxValue, "int");
                case SignatureType.Long:
                    return CheckInteger(token, long.MinValue, long.MaxValue, "long");
                case SignatureType.Double:
                    return CheckDouble(token);
                case SignatureType.Bool:
                    return token.Type == JTokenType.Boolean ? null : "cần true hoặc false" + Received(token);
                case SignatureType.String:
                    return token.Type == JTokenType.String ? null : "cần chuỗi JSON trong nháy kép" + Received(token);
                case SignatureType.IntArray:
                    return CheckArray(token, SignatureType.Int, "mảng các số nguyên kiểu int, ví dụ [1,2,3]");
                case SignatureType.StringArray:
                    return CheckArray(token, SignatureType.String, "mảng các chuỗi, ví dụ [\"a\",\"b\"]");
                default:
                    throw new ArgumentOutOfRangeException("type", type, "Unknown signature type.");
            }
        }

        private static string CheckInteger(JToken token, long min, long max, string typeName)
        {
            var range = " (từ " + Number(min) + " đến " + Number(max) + ")";
            if (token.Type == JTokenType.Float)
            {
                return "cần số nguyên kiểu " + typeName + ", không viết dạng thập phân hoặc số mũ (như 1.0, 1e3)";
            }
            if (token.Type != JTokenType.Integer) return "cần số nguyên kiểu " + typeName + Received(token);

            // Newtonsoft gives Int64, or BigInteger beyond Int64.
            var raw = ((JValue)token).Value;
            if (raw is long)
            {
                var n = (long)raw;
                if (n >= min && n <= max) return null;
            }
            return "số nguyên vượt phạm vi kiểu " + typeName + range;
        }

        private static string CheckDouble(JToken token)
        {
            if (token.Type == JTokenType.Float) return null; // StrictJson already rejects NaN/Infinity/overflow.
            if (token.Type == JTokenType.Integer)
            {
                var raw = ((JValue)token).Value;
                if (raw is BigInteger && double.IsInfinity((double)(BigInteger)raw))
                {
                    return "số vượt phạm vi kiểu double";
                }
                return null;
            }
            return "cần số thực (double)" + Received(token);
        }

        private static string CheckArray(JToken token, SignatureType elementType, string expected)
        {
            var array = token as JArray;
            if (array == null) return "cần " + expected + Received(token);

            for (var i = 0; i < array.Count; i++)
            {
                var error = CheckValue(array[i], elementType);
                if (error != null) return "phần tử thứ " + Number(i + 1) + " của mảng: " + error;
            }
            return null;
        }

        private static string Received(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Integer: return ", nhận được số nguyên";
                case JTokenType.Float: return ", nhận được số thực";
                case JTokenType.String: return ", nhận được chuỗi";
                case JTokenType.Boolean: return ", nhận được true/false";
                case JTokenType.Array: return ", nhận được mảng";
                case JTokenType.Object: return ", nhận được object";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// Index of the first JSON whitespace outside a string, ignoring the trailing run (BR-23 strips it);
        /// -1 when the text is compact. Only called on text that <see cref="StrictJson"/> accepted.
        /// </summary>
        private static int FindWhitespaceOutsideStrings(string json)
        {
            var end = json.Length;
            while (end > 0 && IsJsonWhitespace(json[end - 1])) end--;

            var inString = false;
            for (var i = 0; i < end; i++)
            {
                var c = json[i];
                if (inString)
                {
                    if (c == '\\') i++; // skip the escaped character
                    else if (c == '"') inString = false;
                }
                else if (c == '"')
                {
                    inString = true;
                }
                else if (IsJsonWhitespace(c))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Blank line = empty or only spaces/tabs (JSON whitespace within a line).</summary>
        private static bool IsBlank(string line)
        {
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] != ' ' && line[i] != '\t') return false;
            }
            return true;
        }

        private static bool IsJsonWhitespace(char c)
        {
            return c == ' ' || c == '\t' || c == '\r' || c == '\n';
        }

        private static bool IsJsonWhitespaceOnly(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                if (!IsJsonWhitespace(text[i])) return false;
            }
            return true;
        }

        private static string Number(long n)
        {
            return n.ToString(CultureInfo.InvariantCulture);
        }

        private static Result InputFailure(string message)
        {
            return Result.Failure(Error.Validation(SignatureErrorCodes.TestCaseInvalidInput, message));
        }

        private static Result ExpectedFailure(string message)
        {
            return Result.Failure(Error.Validation(SignatureErrorCodes.TestCaseInvalidExpectedOutput, message));
        }
    }
}
