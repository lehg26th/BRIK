using System;
using System.Globalization;
using System.Text;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// C++17 driver, compiled by the judge's MinGW-w64 g++ with <c>-O2 -std=c++17 -static</c>.
    /// Layout of the generated file:
    /// <code>
    /// #include &lt;bits/stdc++.h&gt;
    /// #include &lt;fcntl.h&gt;
    /// #include &lt;io.h&gt;
    /// using namespace std;
    /// #line 1
    /// &lt;user code: class Solution { public: vector&lt;int&gt; twoSum(vector&lt;int&gt;&amp; nums, int target) ... };&gt;
    /// #line 100000 "brik_driver.cpp"
    /// namespace _brik_driver { ... }
    /// int main() ...
    /// </code>
    /// <list type="bullet">
    /// <item><c>#line 1</c> makes compile errors in the user's code point at the line numbers of their editor.</item>
    /// <item>The method name is the exact camelCase form used by the C++ starter code (<c>twoSum</c>).</item>
    /// <item>stdin/stdout use binary mode with raw UTF-8 bytes so Vietnamese/emoji and <c>\n</c> are not altered by
    /// the Windows CRT text mode. Both <c>std::cout</c> and C <c>stdout</c> are redirected to <c>stderr</c> while
    /// the user's method runs, so stdout carries only the result line.</item>
    /// <item>Driver identifiers live in <c>namespace _brik_driver</c> with <c>_brik_</c> prefixes, which the
    /// signature rules forbid in user names.</item>
    /// </list>
    /// </summary>
    internal sealed class CppJudgeDriverStrategy : IJudgeDriverStrategy
    {
        internal const string Prefix =
            "#include <bits/stdc++.h>\n" +
            "#include <fcntl.h>\n" +
            "#include <io.h>\n" +
            "using namespace std;";

        public Language Language { get { return Language.Cpp; } }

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
            sb.Append("\n#line 100000 \"brik_driver.cpp\"\n\n");

            sb.Append("namespace _brik_driver {\n");
            sb.Append(Runtime);
            sb.Append("    int run()\n");
            sb.Append("    {\n");
            sb.Append("        _setmode(_fileno(stdin), _O_BINARY);\n");
            sb.Append("        std::string text = read_stdin();\n");
            sb.Append("        std::vector<std::string> lines = read_input_lines(text, ").Append(Number(count)).Append(");\n");

            for (var i = 0; i < count; i++)
            {
                var type = signature.Parameters[i].Type;
                sb.Append("        ").Append(TypeName(type)).Append(" arg").Append(Number(i))
                  .Append(" = parse_").Append(Suffix(type)).Append("(lines[").Append(Number(i)).Append("]);\n");
            }

            sb.Append("        int saved_out = _dup(_fileno(stdout));\n");
            sb.Append("        std::fflush(stdout);\n");
            sb.Append("        _dup2(_fileno(stderr), _fileno(stdout));\n");
            sb.Append("        std::streambuf* saved_cout = std::cout.rdbuf(std::cerr.rdbuf());\n");
            sb.Append("        ").Append(TypeName(signature.ReturnType)).Append(" result = Solution().")
              .Append(signature.Name).Append('(').Append(Arguments(count)).Append(");\n");
            sb.Append("        std::cout.flush();\n");
            sb.Append("        std::fflush(stdout);\n");
            sb.Append("        std::cout.rdbuf(saved_cout);\n");
            sb.Append("        std::string out_line = format_").Append(Suffix(signature.ReturnType)).Append("(result) + \"\\n\";\n");
            sb.Append("        FILE* out_file = saved_out >= 0 ? _fdopen(saved_out, \"wb\") : stdout;\n");
            sb.Append("        if (!out_file) return 1;\n");
            sb.Append("        std::fwrite(out_line.data(), 1, out_line.size(), out_file);\n");
            sb.Append("        std::fflush(out_file);\n");
            sb.Append("        if (out_file != stdout) std::fclose(out_file);\n");
            sb.Append("        return 0;\n");
            sb.Append("    }\n");
            sb.Append("}\n\n");

            sb.Append("int main()\n");
            sb.Append("{\n");
            sb.Append("    try {\n");
            sb.Append("        return _brik_driver::run();\n");
            sb.Append("    } catch (const std::exception& ex) {\n");
            sb.Append("        std::cerr << ex.what() << '\\n';\n");
            sb.Append("        return 1;\n");
            sb.Append("    } catch (...) {\n");
            sb.Append("        std::cerr << \"BRIK driver: unhandled error.\" << '\\n';\n");
            sb.Append("        return 1;\n");
            sb.Append("    }\n");
            sb.Append("}\n");

            return sb.ToString();
        }

        private static string TypeName(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return "int";
                case SignatureType.Long: return "long long";
                case SignatureType.Double: return "double";
                case SignatureType.Bool: return "bool";
                case SignatureType.String: return "std::string";
                case SignatureType.IntArray: return "std::vector<int>";
                case SignatureType.StringArray: return "std::vector<std::string>";
                default: throw new ArgumentOutOfRangeException("type", type, "Unsupported signature type.");
            }
        }

        private static string Suffix(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return "int";
                case SignatureType.Long: return "long";
                case SignatureType.Double: return "double";
                case SignatureType.Bool: return "bool";
                case SignatureType.String: return "string";
                case SignatureType.IntArray: return "int_array";
                case SignatureType.StringArray: return "string_array";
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

        internal const string Runtime = @"
    inline std::string read_stdin()
    {
        std::string out;
        char buf[8192];
        std::size_t n;
        while ((n = std::fread(buf, 1, sizeof(buf), stdin)) > 0) {
            out.append(buf, n);
        }
        return out;
    }

    inline std::vector<std::string> read_input_lines(const std::string& text, std::size_t count)
    {
        std::vector<std::string> lines;
        std::string cur;
        for (std::size_t i = 0; i < text.size(); ++i) {
            char c = text[i];
            if (c == '\r') {
                if (i + 1 < text.size() && text[i + 1] == '\n') ++i;
                lines.push_back(cur);
                cur.clear();
            } else if (c == '\n') {
                lines.push_back(cur);
                cur.clear();
            } else {
                cur.push_back(c);
            }
        }
        lines.push_back(cur);

        while (!lines.empty()) {
            const std::string& last = lines.back();
            bool blank = true;
            for (std::size_t i = 0; i < last.size(); ++i) {
                if (last[i] != ' ' && last[i] != '\t') { blank = false; break; }
            }
            if (!blank) break;
            lines.pop_back();
        }

        if (lines.size() != count) {
            throw std::runtime_error(""BRIK driver: expected "" + std::to_string(count) + "" input line(s), got "" + std::to_string(lines.size()) + ""."");
        }
        return lines;
    }

    class JsonReader {
        const std::string& _text;
        std::size_t _pos;

        static bool is_digit(char c) { return c >= '0' && c <= '9'; }

        static unsigned int hex_digit(char c, std::size_t pos)
        {
            if (c >= '0' && c <= '9') return static_cast<unsigned int>(c - '0');
            if (c >= 'a' && c <= 'f') return static_cast<unsigned int>(c - 'a' + 10);
            if (c >= 'A' && c <= 'F') return static_cast<unsigned int>(c - 'A' + 10);
            throw std::runtime_error(""BRIK driver: invalid JSON input (bad \\u escape) at position "" + std::to_string(pos + 1) + ""."");
        }

        unsigned int read_hex4()
        {
            if (_pos + 4 > _text.size()) throw error(""bad \\u escape"");
            unsigned int code = 0;
            for (int i = 0; i < 4; ++i) {
                code = (code * 16U) + hex_digit(_text[_pos], _pos);
                ++_pos;
            }
            return code;
        }

        static void append_utf8(std::string& out, unsigned int cp)
        {
            if (cp <= 0x7FU) {
                out.push_back(static_cast<char>(cp));
            } else if (cp <= 0x7FFU) {
                out.push_back(static_cast<char>(0xC0U | (cp >> 6)));
                out.push_back(static_cast<char>(0x80U | (cp & 0x3FU)));
            } else if (cp <= 0xFFFFU) {
                out.push_back(static_cast<char>(0xE0U | (cp >> 12)));
                out.push_back(static_cast<char>(0x80U | ((cp >> 6) & 0x3FU)));
                out.push_back(static_cast<char>(0x80U | (cp & 0x3FU)));
            } else {
                out.push_back(static_cast<char>(0xF0U | (cp >> 18)));
                out.push_back(static_cast<char>(0x80U | ((cp >> 12) & 0x3FU)));
                out.push_back(static_cast<char>(0x80U | ((cp >> 6) & 0x3FU)));
                out.push_back(static_cast<char>(0x80U | (cp & 0x3FU)));
            }
        }

        void skip_ws()
        {
            while (_pos < _text.size() && (_text[_pos] == ' ' || _text[_pos] == '\t' || _text[_pos] == '\n' || _text[_pos] == '\r')) {
                ++_pos;
            }
        }

        bool try_consume(char c)
        {
            skip_ws();
            if (_pos < _text.size() && _text[_pos] == c) { ++_pos; return true; }
            return false;
        }

        void expect(char c)
        {
            if (!try_consume(c)) throw error(std::string(""expected '"") + c + ""'"");
        }

        std::string read_number(bool integer_only)
        {
            skip_ws();
            std::size_t start = _pos;
            if (_pos < _text.size() && _text[_pos] == '-') ++_pos;
            if (_pos >= _text.size() || !is_digit(_text[_pos])) throw error(""expected a number"");
            if (_text[_pos] == '0') ++_pos;
            else while (_pos < _text.size() && is_digit(_text[_pos])) ++_pos;

            if (_pos < _text.size() && _text[_pos] == '.') {
                if (integer_only) throw error(""expected an integer"");
                ++_pos;
                if (_pos >= _text.size() || !is_digit(_text[_pos])) throw error(""expected a digit"");
                while (_pos < _text.size() && is_digit(_text[_pos])) ++_pos;
            }

            if (_pos < _text.size() && (_text[_pos] == 'e' || _text[_pos] == 'E')) {
                if (integer_only) throw error(""expected an integer"");
                ++_pos;
                if (_pos < _text.size() && (_text[_pos] == '+' || _text[_pos] == '-')) ++_pos;
                if (_pos >= _text.size() || !is_digit(_text[_pos])) throw error(""expected a digit"");
                while (_pos < _text.size() && is_digit(_text[_pos])) ++_pos;
            }

            return _text.substr(start, _pos - start);
        }

        std::runtime_error error(const std::string& msg) const
        {
            return std::runtime_error(""BRIK driver: invalid JSON input ("" + msg + "") at position "" + std::to_string(_pos + 1) + ""."");
        }

    public:
        explicit JsonReader(const std::string& text) : _text(text), _pos(0) {}

        void read_end()
        {
            skip_ws();
            if (_pos != _text.size()) throw error(""unexpected characters after the value"");
        }

        long long read_long()
        {
            std::string num = read_number(true);
            errno = 0;
            char* end = nullptr;
            long long val = std::strtoll(num.c_str(), &end, 10);
            if (errno == ERANGE || end != num.c_str() + num.size()) throw error(""integer out of range"");
            return val;
        }

        int read_int()
        {
            long long val = read_long();
            if (val < static_cast<long long>(INT_MIN) || val > static_cast<long long>(INT_MAX)) throw error(""int out of range"");
            return static_cast<int>(val);
        }

        double read_double()
        {
            std::string num = read_number(false);
            char* end = nullptr;
            double val = std::strtod(num.c_str(), &end);
            if (end != num.c_str() + num.size() || !std::isfinite(val)) throw error(""number out of range"");
            return val;
        }

        bool read_bool()
        {
            skip_ws();
            if (_pos + 4 <= _text.size() && _text.compare(_pos, 4, ""true"") == 0) { _pos += 4; return true; }
            if (_pos + 5 <= _text.size() && _text.compare(_pos, 5, ""false"") == 0) { _pos += 5; return false; }
            throw error(""expected true or false"");
        }

        std::string read_string()
        {
            skip_ws();
            if (_pos >= _text.size() || _text[_pos] != '""') throw error(""expected a string"");
            ++_pos;
            std::string out;
            while (true) {
                if (_pos >= _text.size()) throw error(""unterminated string"");
                unsigned char uc = static_cast<unsigned char>(_text[_pos++]);
                if (uc == '""') return out;
                if (uc < 0x20U) throw error(""unescaped control character in string"");
                if (uc != '\\') { out.push_back(static_cast<char>(uc)); continue; }

                if (_pos >= _text.size()) throw error(""unterminated string"");
                char e = _text[_pos++];
                switch (e) {
                    case '""': out.push_back('""'); break;
                    case '\\': out.push_back('\\'); break;
                    case '/': out.push_back('/'); break;
                    case 'b': out.push_back('\b'); break;
                    case 'f': out.push_back('\f'); break;
                    case 'n': out.push_back('\n'); break;
                    case 'r': out.push_back('\r'); break;
                    case 't': out.push_back('\t'); break;
                    case 'u': {
                        unsigned int cp = read_hex4();
                        if (cp >= 0xD800U && cp <= 0xDBFFU) {
                            if (_pos + 2 <= _text.size() && _text[_pos] == '\\' && _text[_pos + 1] == 'u') {
                                _pos += 2;
                                unsigned int low = read_hex4();
                                if (low < 0xDC00U || low > 0xDFFFU) throw error(""bad surrogate pair"");
                                cp = 0x10000U + (((cp - 0xD800U) << 10) | (low - 0xDC00U));
                            } else {
                                throw error(""unpaired high surrogate"");
                            }
                        } else if (cp >= 0xDC00U && cp <= 0xDFFFU) {
                            throw error(""unpaired low surrogate"");
                        }
                        append_utf8(out, cp);
                        break;
                    }
                    default:
                        throw error(""bad escape"");
                }
            }
        }

        std::vector<int> read_int_array()
        {
            std::vector<int> list;
            expect('[');
            if (try_consume(']')) return list;
            do { list.push_back(read_int()); } while (try_consume(','));
            expect(']');
            return list;
        }

        std::vector<std::string> read_string_array()
        {
            std::vector<std::string> list;
            expect('[');
            if (try_consume(']')) return list;
            do { list.push_back(read_string()); } while (try_consume(','));
            expect(']');
            return list;
        }
    };

    inline int parse_int(const std::string& line) { JsonReader r(line); int v = r.read_int(); r.read_end(); return v; }
    inline long long parse_long(const std::string& line) { JsonReader r(line); long long v = r.read_long(); r.read_end(); return v; }
    inline double parse_double(const std::string& line) { JsonReader r(line); double v = r.read_double(); r.read_end(); return v; }
    inline bool parse_bool(const std::string& line) { JsonReader r(line); bool v = r.read_bool(); r.read_end(); return v; }
    inline std::string parse_string(const std::string& line) { JsonReader r(line); std::string v = r.read_string(); r.read_end(); return v; }
    inline std::vector<int> parse_int_array(const std::string& line) { JsonReader r(line); std::vector<int> v = r.read_int_array(); r.read_end(); return v; }
    inline std::vector<std::string> parse_string_array(const std::string& line) { JsonReader r(line); std::vector<std::string> v = r.read_string_array(); r.read_end(); return v; }

    inline std::string format_int(int value) { return std::to_string(value); }
    inline std::string format_long(long long value) { return std::to_string(value); }
    inline std::string format_double(double value)
    {
        if (!std::isfinite(value)) return ""null"";
        char buf[64];
        std::snprintf(buf, sizeof(buf), ""%.17g"", value);
        return std::string(buf);
    }
    inline std::string format_bool(bool value) { return value ? ""true"" : ""false""; }

    inline std::string format_string(const std::string& value)
    {
        static const char hex[] = ""0123456789abcdef"";
        std::string out;
        out.reserve(value.size() + 2);
        out.push_back('""');
        for (std::size_t i = 0; i < value.size(); ++i) {
            unsigned char c = static_cast<unsigned char>(value[i]);
            switch (c) {
                case '""': out += ""\\\""""; break;
                case '\\': out += ""\\\\""; break;
                case '\n': out += ""\\n""; break;
                case '\r': out += ""\\r""; break;
                case '\t': out += ""\\t""; break;
                case '\b': out += ""\\b""; break;
                case '\f': out += ""\\f""; break;
                default:
                    if (c < 0x20U) {
                        out += ""\\u00"";
                        out.push_back(hex[(c >> 4) & 0x0FU]);
                        out.push_back(hex[c & 0x0FU]);
                    } else {
                        out.push_back(static_cast<char>(c));
                    }
                    break;
            }
        }
        out.push_back('""');
        return out;
    }

    inline std::string format_int_array(const std::vector<int>& value)
    {
        std::string out = ""["";
        for (std::size_t i = 0; i < value.size(); ++i) {
            if (i > 0) out.push_back(',');
            out += format_int(value[i]);
        }
        out.push_back(']');
        return out;
    }

    inline std::string format_string_array(const std::vector<std::string>& value)
    {
        std::string out = ""["";
        for (std::size_t i = 0; i < value.size(); ++i) {
            if (i > 0) out.push_back(',');
            out += format_string(value[i]);
        }
        out.push_back(']');
        return out;
    }
";
    }
}
