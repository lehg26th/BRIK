using System;
using System.Globalization;
using System.Text;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Python 3 driver (run as <c>python -I -B -X utf8 main.py</c>). Layout of the generated file:
    /// <code>
    /// from typing import Dict, List, Optional, Set, Tuple   # 1 line: the starter code annotates with List[int]
    /// &lt;user code: class Solution: def twoSum(self, nums, target) ...&gt;
    /// &lt;driver: read stdin → json.loads per line → Solution().twoSum(...) → json.dumps compact&gt;
    /// </code>
    /// Every driver identifier starts with <c>_brik</c>: signature names cannot start with '_' (IdentifierRules),
    /// so they never clash with parameter names. Output: <c>json.dumps(result, separators=(',',':'),
    /// ensure_ascii=False)</c>, i.e. <c>[0,1]</c>, <c>true</c>, raw non-ASCII characters, floats by repr.
    /// </summary>
    internal sealed class PythonJudgeDriverStrategy : IJudgeDriverStrategy
    {
        /// <summary>Exactly one line, so the user's code starts at line 2.</summary>
        internal const string Prefix = "from typing import Dict, List, Optional, Set, Tuple";

        public Language Language { get { return Language.Python; } }

        public string BuildProgram(FunctionSignature signature, string userCode)
        {
            if (signature == null) throw new ArgumentNullException("signature");
            if (userCode == null) throw new ArgumentNullException("userCode");

            var count = signature.Parameters.Count;
            var sb = new StringBuilder(userCode.Length + 2048);
            sb.Append(Prefix).Append('\n');
            sb.Append(userCode);
            // Always a fresh line: user code may end without "\n" (or inside a trailing comment).
            sb.Append("\n\n");

            sb.Append("import sys as _brik_sys\n");
            sb.Append("import json as _brik_json\n");
            sb.Append("\n");
            sb.Append("def _brik_main():\n");
            sb.Append("    _brik_text = _brik_sys.stdin.read()\n");
            sb.Append("    _brik_lines = _brik_text.replace('\\r\\n', '\\n').replace('\\r', '\\n').split('\\n')\n");
            sb.Append("    while _brik_lines and _brik_lines[-1].strip(' \\t') == '':\n");
            sb.Append("        _brik_lines.pop()\n");
            sb.Append("    if len(_brik_lines) != ").Append(Number(count)).Append(":\n");
            sb.Append("        raise ValueError('BRIK driver: expected ").Append(Number(count))
              .Append(" input line(s), got %d' % len(_brik_lines))\n");

            for (var i = 0; i < count; i++)
            {
                var load = "_brik_json.loads(_brik_lines[" + Number(i) + "])";
                // JSON "2" loads as int; a double parameter must still be a float inside the user's function.
                if (signature.Parameters[i].Type == SignatureType.Double) load = "float(" + load + ")";
                sb.Append("    _brik_a").Append(Number(i)).Append(" = ").Append(load).Append('\n');
            }

            // print() in the user's code goes to stderr, so stdout only carries the result.
            sb.Append("    _brik_out = _brik_sys.stdout\n");
            sb.Append("    _brik_sys.stdout = _brik_sys.stderr\n");
            sb.Append("    _brik_result = Solution().").Append(signature.Name).Append('(').Append(Arguments(count)).Append(")\n");
            sb.Append("    _brik_sys.stdout = _brik_out\n");
            sb.Append("    _brik_out.write(_brik_json.dumps(_brik_result, separators=(',', ':'), ensure_ascii=False) + '\\n')\n");
            sb.Append("    _brik_out.flush()\n");
            sb.Append("\n");
            sb.Append("_brik_main()\n");

            return sb.ToString();
        }

        private static string Arguments(int count)
        {
            var parts = new string[count];
            for (var i = 0; i < count; i++) parts[i] = "_brik_a" + Number(i);
            return string.Join(", ", parts);
        }

        private static string Number(int n)
        {
            return n.ToString(CultureInfo.InvariantCulture);
        }
    }
}
