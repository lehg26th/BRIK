using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>
    /// BR-24 rules for function/parameter names. These names are pasted into generated C#, Python 3 and
    /// C++ source (F-14 templates, F-24 judge driver), so this is the code-injection boundary:
    /// <list type="bullet">
    /// <item><c>^[A-Za-z][A-Za-z0-9_]*$</c>, 1..50 chars, no <c>__</c>. No leading <c>_</c> because C++ reserves
    /// <c>_X</c>/<c>__</c>; as a bonus, generators may use <c>_brik...</c> names for their own locals without clashes.</item>
    /// <item>Not a keyword of C#, Python 3 or C++ (union of the three lists, contextual keywords included),
    /// nor a name the generated code itself relies on (<c>Solution</c>, <c>main</c>, <c>self</c>, <c>std</c>...).
    /// Comparison is case-sensitive (all three languages are), so <c>True</c> is rejected but <c>Int</c> is not.</item>
    /// </list>
    /// </summary>
    internal static class IdentifierRules
    {
        internal const int MaxLength = 50;

        // \z, not $: in .NET "$" also matches before a final "\n", which would let "abc\n" through.
        private static readonly Regex Pattern = new Regex(@"^[A-Za-z][A-Za-z0-9_]*\z", RegexOptions.CultureInvariant);

        private static readonly HashSet<string> Reserved = new HashSet<string>(StringComparer.Ordinal)
        {
            // C# keywords
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
            "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event",
            "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if",
            "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null",
            "object", "operator", "out", "override", "params", "private", "protected", "public", "readonly",
            "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct",
            "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
            "using", "virtual", "void", "volatile", "while",
            // C# contextual keywords
            "add", "allows", "alias", "and", "ascending", "args", "async", "await", "by", "descending", "dynamic",
            "equals", "field", "file", "from", "get", "global", "group", "init", "into", "join", "let", "managed",
            "nameof", "nint", "not", "notnull", "nuint", "on", "or", "orderby", "partial", "record", "remove",
            "required", "scoped", "select", "set", "unmanaged", "value", "var", "when", "where", "with", "yield",

            // Python 3 keywords and soft keywords
            "False", "None", "True", "assert", "def", "del", "elif", "except", "lambda", "nonlocal", "pass",
            "raise", "match", "case", "type", "print", "exec",

            // C++ keywords, alternative tokens and identifiers with special meaning
            "alignas", "alignof", "and_eq", "asm", "auto", "bitand", "bitor", "char8_t", "char16_t", "char32_t",
            "compl", "concept", "consteval", "constexpr", "constinit", "const_cast", "co_await", "co_return",
            "co_yield", "decltype", "delete", "dynamic_cast", "export", "final", "friend", "import", "inline",
            "module", "mutable", "noexcept", "not_eq", "nullptr", "or_eq", "register", "reinterpret_cast",
            "requires", "signed", "static_assert", "static_cast", "template", "thread_local", "typedef",
            "typeid", "typename", "union", "unsigned", "wchar_t", "xor", "xor_eq", "NULL",

            // Names used by the generated templates / judge drivers (F-14, F-24)
            "Solution", "Program", "Main", "main", "self", "cls", "std", "vector", "cin", "cout", "endl",
            "List", "json", "sys", "System", "Console", "String",

            // Python builtins/modules (audit M-2): a parameter with this name shadows a builtin the
            // generated driver or the user's code relies on, or an imported module.
            "len", "str", "int", "float", "list", "dict", "set", "tuple", "range", "input", "open", "eval",
            "exec", "print", "map", "filter", "sum", "min", "max", "abs", "sorted", "object", "type", "id",
            "iter", "next", "os", "sys", "subprocess", "builtins", "math",

            // C/C++ library functions, macros and typedefs (audit M-2): with <bits/stdc++.h>/<cstdio> and
            // "using namespace std" these names clash or are macros, so the generated program would not compile.
            "printf", "scanf", "puts", "gets", "system", "exit", "abort", "malloc", "free", "stdin", "stdout",
            "stderr", "size_t", "int64_t", "int32_t", "EOF", "INT_MAX", "INT_MIN", "LLONG_MAX", "LLONG_MIN",
            "assert", "string", "map", "set",

            // C# BCL types and object members (audit M-2): hide types the driver uses or members of Solution.
            "Math", "Object", "Array", "Exception", "Equals", "ToString", "GetHashCode", "GetType", "Linq"
        };

        /// <summary>
        /// Names that are reserved in their C# PascalCase form: the C# starter code and judge driver turn the
        /// function name <c>twoSum</c> into the method <c>TwoSum</c> of class <c>Solution</c>, so <c>solution</c>
        /// would become a member named like its enclosing type (CS0542), <c>main</c>/<c>program</c> would mimic the
        /// entry point, and <c>toString</c>/<c>getType</c>... would hide <see cref="object"/> members. Applied to
        /// parameter names too (simpler rule, no seed problem uses any of them). The driver's own names
        /// (<c>__BrikJudgeDriver</c>, <c>_brik...</c>) cannot be produced: names cannot contain "__" or start with '_'.
        /// </summary>
        private static readonly HashSet<string> ReservedPascalCase = new HashSet<string>(StringComparer.Ordinal)
        {
            "Solution", "Main", "Program",
            "Equals", "GetHashCode", "GetType", "ToString", "Finalize", "MemberwiseClone", "ReferenceEquals"
        };

        /// <summary>
        /// Null when <paramref name="name"/> is acceptable; otherwise a Vietnamese reason
        /// (without a trailing period) that does not repeat the name.
        /// </summary>
        internal static string Check(string name)
        {
            if (string.IsNullOrEmpty(name)) return "không được để trống";
            if (name.Length > MaxLength) return "dài quá " + MaxLength + " ký tự";
            if (!Pattern.IsMatch(name)) return "chỉ gồm chữ cái tiếng Anh, chữ số, dấu '_' và phải bắt đầu bằng chữ cái";
            if (name.IndexOf("__", StringComparison.Ordinal) >= 0) return "không được chứa hai dấu '_' liền nhau";
            if (Reserved.Contains(name)) return "trùng từ khóa hoặc tên dành riêng của C#, Python hoặc C++";
            if (string.Equals(name, "solution", StringComparison.OrdinalIgnoreCase) || ReservedPascalCase.Contains(ToPascalCase(name)))
            {
                return "trùng tên dành riêng của code sinh ra (Solution, Main, ToString...) khi viết hoa chữ cái đầu";
            }
            return null;
        }

        /// <summary>Same rule as the C# starter code / judge driver: first letter upper-cased.</summary>
        private static string ToPascalCase(string name)
        {
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }
    }
}
