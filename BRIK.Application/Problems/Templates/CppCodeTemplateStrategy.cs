using System;
using System.Linq;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    internal sealed class CppCodeTemplateStrategy : ILanguageCodeTemplateStrategy
    {
        public Language Language { get { return Language.Cpp; } }

        public string Generate(FunctionSignature signature)
        {
            if (signature == null) throw new ArgumentNullException("signature");

            var returnType = MapReturnType(signature.ReturnType);
            var parameters = string.Join(", ", signature.Parameters.Select(p => MapParamType(p.Type) + " " + p.Name));

            return string.Join("\n", new[]
            {
                "class Solution {",
                "public:",
                "    " + returnType + " " + signature.Name + "(" + parameters + ") {",
                "        // TODO: Viết lời giải của bạn ở đây",
                "    }",
                "};"
            });
        }

        private static string MapReturnType(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return "int";
                case SignatureType.Long: return "long long";
                case SignatureType.Double: return "double";
                case SignatureType.Bool: return "bool";
                case SignatureType.String: return "string";
                case SignatureType.IntArray: return "vector<int>";
                case SignatureType.StringArray: return "vector<string>";
                default: throw new ArgumentOutOfRangeException("type", type, "Unsupported signature type.");
            }
        }

        private static string MapParamType(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.String: return "string";
                case SignatureType.IntArray: return "vector<int>&";
                case SignatureType.StringArray: return "vector<string>&";
                default: return MapReturnType(type);
            }
        }
    }
}
