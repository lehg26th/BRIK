using System;
using System.Linq;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    internal sealed class PythonCodeTemplateStrategy : ILanguageCodeTemplateStrategy
    {
        public Language Language { get { return Language.Python; } }

        public string Generate(FunctionSignature signature)
        {
            if (signature == null) throw new ArgumentNullException("signature");

            var returnType = MapType(signature.ReturnType);
            var parameters = string.Join(", ", signature.Parameters.Select(p => p.Name + ": " + MapType(p.Type)));

            return string.Join("\n", new[]
            {
                "class Solution:",
                "    def " + signature.Name + "(self, " + parameters + ") -> " + returnType + ":",
                "        # TODO: Viết lời giải của bạn ở đây",
                "        pass"
            });
        }

        private static string MapType(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return "int";
                case SignatureType.Long: return "int";
                case SignatureType.Double: return "float";
                case SignatureType.Bool: return "bool";
                case SignatureType.String: return "str";
                case SignatureType.IntArray: return "List[int]";
                case SignatureType.StringArray: return "List[str]";
                default: throw new ArgumentOutOfRangeException("type", type, "Unsupported signature type.");
            }
        }
    }
}
