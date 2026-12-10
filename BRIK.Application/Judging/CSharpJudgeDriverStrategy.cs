using System;
using System.Globalization;
using System.Text;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// C# driver, compiled by the judge's csc with <c>-langversion:7.3</c> for .NET Framework 4.x, so the
    /// driver only uses net4x BCL APIs (no System.Text.Json; a small strict JSON reader is embedded).
    /// Layout of the generated file:
    /// <code>
    /// using System; using System.Collections.Generic; using System.Linq; using System.Text;
    /// #line 1
    /// &lt;user code: public class Solution { public int[] TwoSum(int[] nums, int target) ... }&gt;
    /// #line default
    /// internal static class __BrikJudgeDriver { static void Main() ... }
    /// </code>
    /// <list type="bullet">
    /// <item><c>#line 1</c> makes compile errors in the user's code point at the line numbers of their editor.</item>
    /// <item>The method name is the PascalCase form used by the starter code (<c>twoSum</c> → <c>TwoSum</c>).</item>
    /// <item>Arguments and the result are declared with the signature types, so a user who changes a
    /// parameter/return type gets a compile error instead of a silent conversion.</item>
    /// <item>stdin/stdout are wrapped in UTF-8 without BOM (redirected stdio uses the ANSI code page on
    /// .NET Framework; <c>Console.OutputEncoding</c> is deliberately not touched). <c>Console.Out</c> is pointed
    /// at stderr while the user's code runs, so stdout carries only the result line.</item>
    /// <item>Driver names contain "__", which the signature rules forbid, and every BCL reference is <c>global::</c>-qualified,
    /// so a user type named e.g. <c>Console</c> or <c>List</c> cannot hijack the driver.</item>
    /// </list>
    /// </summary>
    internal sealed class CSharpJudgeDriverStrategy : IJudgeDriverStrategy
    {
        internal const string DriverClassName = "__BrikJudgeDriver";

        /// <summary>One line (the user's code is renumbered from 1 by <c>#line 1</c> anyway).</summary>
        internal const string Prefix = "using System; using System.Collections.Generic; using System.Linq; using System.Text;";

        public Language Language { get { return Language.CSharp; } }

        public string BuildProgram(FunctionSignature signature, string userCode)
        {
            if (signature == null) throw new ArgumentNullException("signature");
            if (userCode == null) throw new ArgumentNullException("userCode");

            var count = signature.Parameters.Count;
            var sb = new StringBuilder(userCode.Length + Runtime.Length + 2048);
            sb.Append(Prefix).Append('\n');
            sb.Append("#line 1\n");
            sb.Append(userCode);
            // Always a fresh line: user code may end without "\n" (or inside a trailing // comment).
            sb.Append("\n#line default\n\n");

            sb.Append("internal static class ").Append(DriverClassName).Append('\n');
            sb.Append("{\n");
            sb.Append("    private static void Main()\n");
            sb.Append("    {\n");
            sb.Append("        var utf8 = new global::System.Text.UTF8Encoding(false);\n");
            sb.Append("        global::System.Console.SetIn(new global::System.IO.StreamReader(global::System.Console.OpenStandardInput(), utf8));\n");
            sb.Append("        var stdout = new global::System.IO.StreamWriter(global::System.Console.OpenStandardOutput(), utf8);\n");
            sb.Append("        var userOut = new global::System.IO.StreamWriter(global::System.Console.OpenStandardError(), utf8);\n");
            sb.Append("        userOut.AutoFlush = true;\n");
            sb.Append("        string[] lines = ReadInputLines(global::System.Console.In.ReadToEnd(), ").Append(Number(count)).Append(");\n");

            for (var i = 0; i < count; i++)
            {
                var type = signature.Parameters[i].Type;
                sb.Append("        ").Append(TypeName(type)).Append(" arg").Append(Number(i))
                  .Append(" = Parse").Append(Suffix(type)).Append("(lines[").Append(Number(i)).Append("]);\n");
            }

            sb.Append("        global::System.Console.SetOut(userOut);\n");
            sb.Append("        ").Append(TypeName(signature.ReturnType)).Append(" result = new global::Solution().")
              .Append(CSharpMethodName(signature.Name)).Append('(').Append(Arguments(count)).Append(");\n");
            sb.Append("        stdout.Write(Format").Append(Suffix(signature.ReturnType)).Append("(result));\n");
            sb.Append("        stdout.Write('\\n');\n");
            sb.Append("        stdout.Flush();\n");
            sb.Append("    }\n");
            sb.Append(Runtime);
            sb.Append("}\n");

            return sb.ToString();
        }

        /// <summary>
        /// Same rule as the C# starter code (<c>CSharpCodeTemplateStrategy</c>): first letter upper-cased.
        /// Duplicated on purpose (that class is private); a test keeps both in sync.
        /// </summary>
        internal static string CSharpMethodName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        private static string TypeName(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return "int";
                case SignatureType.Long: return "long";
                case SignatureType.Double: return "double";
                case SignatureType.Bool: return "bool";
                case SignatureType.String: return "string";
                case SignatureType.IntArray: return "int[]";
                case SignatureType.StringArray: return "string[]";
                default: throw new ArgumentOutOfRangeException("type", type, "Unsupported signature type.");
            }
        }

        /// <summary>Suffix of the Parse*/Format* helpers in <see cref="Runtime"/>.</summary>
        private static string Suffix(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return "Int";
                case SignatureType.Long: return "Long";
                case SignatureType.Double: return "Double";
                case SignatureType.Bool: return "Bool";
                case SignatureType.String: return "String";
                case SignatureType.IntArray: return "IntArray";
                case SignatureType.StringArray: return "StringArray";
                default: throw new ArgumentOutOfRangeException("type", type, "Unsupported signature type.");
            }
        }

        private static string Arguments(int count)
        {
            var parts = new string[count];
            for (var i = 0; i < count; i++) parts[i] = "arg" + Number(i);
            return string.Join(", ", parts);
        }

        private static string Number(int n)
        {
            return n.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Fixed members of the driver class (C# 7.3, net4x only). Input: strict RFC 8259 values of the
        /// 7 signature types, JSON whitespace allowed around them; anything else throws FormatException (→ RE).
        /// Output: compact JSON; strings are escaped exactly like Python's <c>json.dumps(ensure_ascii=False)</c>
        /// (<c>\" \\ \n \r \t \b \f</c>, other control characters as lowercase <c>\u00xx</c>, everything else raw),
        /// so both languages print the same text for the same value. Doubles use "R" (round-trip); the judge
        /// compares doubles numerically anyway. A null string/array is printed as <c>null</c> (never expected → WA).
        /// </summary>
        internal const string Runtime = @"
    private static string[] ReadInputLines(string text, int count)
    {
        var lines = new global::System.Collections.Generic.List<string>(text.Replace(""\r\n"", ""\n"").Replace('\r', '\n').Split('\n'));
        while (lines.Count > 0 && lines[lines.Count - 1].Trim(' ', '\t').Length == 0) lines.RemoveAt(lines.Count - 1);
        if (lines.Count != count)
        {
            throw new global::System.FormatException(""BRIK driver: expected "" + count + "" input line(s), got "" + lines.Count + ""."");
        }
        return lines.ToArray();
    }

    private static int ParseInt(string line) { var r = new JsonReader(line); var v = r.ReadInt(); r.ReadEnd(); return v; }
    private static long ParseLong(string line) { var r = new JsonReader(line); var v = r.ReadLong(); r.ReadEnd(); return v; }
    private static double ParseDouble(string line) { var r = new JsonReader(line); var v = r.ReadDouble(); r.ReadEnd(); return v; }
    private static bool ParseBool(string line) { var r = new JsonReader(line); var v = r.ReadBool(); r.ReadEnd(); return v; }
    private static string ParseString(string line) { var r = new JsonReader(line); var v = r.ReadString(); r.ReadEnd(); return v; }
    private static int[] ParseIntArray(string line) { var r = new JsonReader(line); var v = r.ReadIntArray(); r.ReadEnd(); return v; }
    private static string[] ParseStringArray(string line) { var r = new JsonReader(line); var v = r.ReadStringArray(); r.ReadEnd(); return v; }

    private static string FormatInt(int value) { return value.ToString(global::System.Globalization.CultureInfo.InvariantCulture); }
    private static string FormatLong(long value) { return value.ToString(global::System.Globalization.CultureInfo.InvariantCulture); }
    private static string FormatDouble(double value) { return value.ToString(""R"", global::System.Globalization.CultureInfo.InvariantCulture); }
    private static string FormatBool(bool value) { return value ? ""true"" : ""false""; }

    private static string FormatString(string value)
    {
        if (value == null) return ""null"";
        var sb = new global::System.Text.StringBuilder(value.Length + 2);
        sb.Append('""');
        foreach (var c in value)
        {
            switch (c)
            {
                case '""': sb.Append(""\\\""""); break;
                case '\\': sb.Append(""\\\\""); break;
                case '\n': sb.Append(""\\n""); break;
                case '\r': sb.Append(""\\r""); break;
                case '\t': sb.Append(""\\t""); break;
                case '\b': sb.Append(""\\b""); break;
                case '\f': sb.Append(""\\f""); break;
                default:
                    if (c < ' ') sb.Append(""\\u"").Append(((int)c).ToString(""x4"", global::System.Globalization.CultureInfo.InvariantCulture));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('""');
        return sb.ToString();
    }

    private static string FormatIntArray(int[] value)
    {
        if (value == null) return ""null"";
        var parts = new string[value.Length];
        for (var i = 0; i < value.Length; i++) parts[i] = FormatInt(value[i]);
        return ""["" + string.Join("","", parts) + ""]"";
    }

    private static string FormatStringArray(string[] value)
    {
        if (value == null) return ""null"";
        var parts = new string[value.Length];
        for (var i = 0; i < value.Length; i++) parts[i] = FormatString(value[i]);
        return ""["" + string.Join("","", parts) + ""]"";
    }

    private sealed class JsonReader
    {
        private readonly string _text;
        private int _pos;

        public JsonReader(string text) { _text = text; }

        public void ReadEnd()
        {
            SkipWhitespace();
            if (_pos != _text.Length) throw Error(""unexpected characters after the value"");
        }

        public int ReadInt()
        {
            return int.Parse(ReadNumber(true), global::System.Globalization.NumberStyles.AllowLeadingSign, global::System.Globalization.CultureInfo.InvariantCulture);
        }

        public long ReadLong()
        {
            return long.Parse(ReadNumber(true), global::System.Globalization.NumberStyles.AllowLeadingSign, global::System.Globalization.CultureInfo.InvariantCulture);
        }

        public double ReadDouble()
        {
            var styles = global::System.Globalization.NumberStyles.AllowLeadingSign
                | global::System.Globalization.NumberStyles.AllowDecimalPoint
                | global::System.Globalization.NumberStyles.AllowExponent;
            var value = double.Parse(ReadNumber(false), styles, global::System.Globalization.CultureInfo.InvariantCulture);
            if (double.IsInfinity(value) || double.IsNaN(value)) throw Error(""number out of range"");
            return value;
        }

        public bool ReadBool()
        {
            SkipWhitespace();
            if (string.CompareOrdinal(_text, _pos, ""true"", 0, 4) == 0) { _pos += 4; return true; }
            if (string.CompareOrdinal(_text, _pos, ""false"", 0, 5) == 0) { _pos += 5; return false; }
            throw Error(""expected true or false"");
        }

        public string ReadString()
        {
            SkipWhitespace();
            if (_pos >= _text.Length || _text[_pos] != '""') throw Error(""expected a string"");
            _pos++;
            var sb = new global::System.Text.StringBuilder();
            while (true)
            {
                if (_pos >= _text.Length) throw Error(""unterminated string"");
                var c = _text[_pos++];
                if (c == '""') return sb.ToString();
                if (c < ' ') throw Error(""unescaped control character in string"");
                if (c != '\\') { sb.Append(c); continue; }

                if (_pos >= _text.Length) throw Error(""unterminated string"");
                var e = _text[_pos++];
                switch (e)
                {
                    case '""': sb.Append('""'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (_pos + 4 > _text.Length) throw Error(""bad \\u escape"");
                        var code = 0;
                        for (var i = 0; i < 4; i++)
                        {
                            var h = _text[_pos++];
                            int digit;
                            if (h >= '0' && h <= '9') digit = h - '0';
                            else if (h >= 'a' && h <= 'f') digit = h - 'a' + 10;
                            else if (h >= 'A' && h <= 'F') digit = h - 'A' + 10;
                            else throw Error(""bad \\u escape"");
                            code = (code * 16) + digit;
                        }
                        sb.Append((char)code);
                        break;
                    default:
                        throw Error(""bad escape"");
                }
            }
        }

        public int[] ReadIntArray()
        {
            var list = new global::System.Collections.Generic.List<int>();
            Expect('[');
            if (TryConsume(']')) return list.ToArray();
            do { list.Add(ReadInt()); } while (TryConsume(','));
            Expect(']');
            return list.ToArray();
        }

        public string[] ReadStringArray()
        {
            var list = new global::System.Collections.Generic.List<string>();
            Expect('[');
            if (TryConsume(']')) return list.ToArray();
            do { list.Add(ReadString()); } while (TryConsume(','));
            Expect(']');
            return list.ToArray();
        }

        /// <summary>RFC 8259: [-] (0 | [1-9][0-9]*) [. digits] [(e|E) [+|-] digits].</summary>
        private string ReadNumber(bool integerOnly)
        {
            SkipWhitespace();
            var start = _pos;
            if (_pos < _text.Length && _text[_pos] == '-') _pos++;
            if (_pos >= _text.Length || !IsDigit(_text[_pos])) throw Error(""expected a number"");
            if (_text[_pos] == '0') _pos++;
            else while (_pos < _text.Length && IsDigit(_text[_pos])) _pos++;

            if (_pos < _text.Length && _text[_pos] == '.')
            {
                if (integerOnly) throw Error(""expected an integer"");
                _pos++;
                if (_pos >= _text.Length || !IsDigit(_text[_pos])) throw Error(""expected a digit"");
                while (_pos < _text.Length && IsDigit(_text[_pos])) _pos++;
            }

            if (_pos < _text.Length && (_text[_pos] == 'e' || _text[_pos] == 'E'))
            {
                if (integerOnly) throw Error(""expected an integer"");
                _pos++;
                if (_pos < _text.Length && (_text[_pos] == '+' || _text[_pos] == '-')) _pos++;
                if (_pos >= _text.Length || !IsDigit(_text[_pos])) throw Error(""expected a digit"");
                while (_pos < _text.Length && IsDigit(_text[_pos])) _pos++;
            }

            return _text.Substring(start, _pos - start);
        }

        private void Expect(char c)
        {
            if (!TryConsume(c)) throw Error(""expected '"" + c + ""'"");
        }

        private bool TryConsume(char c)
        {
            SkipWhitespace();
            if (_pos < _text.Length && _text[_pos] == c) { _pos++; return true; }
            return false;
        }

        private void SkipWhitespace()
        {
            while (_pos < _text.Length && (_text[_pos] == ' ' || _text[_pos] == '\t' || _text[_pos] == '\n' || _text[_pos] == '\r')) _pos++;
        }

        private static bool IsDigit(char c) { return c >= '0' && c <= '9'; }

        private global::System.FormatException Error(string message)
        {
            return new global::System.FormatException(""BRIK driver: invalid JSON input ("" + message + "") at position "" + (_pos + 1) + ""."");
        }
    }
";
    }
}
