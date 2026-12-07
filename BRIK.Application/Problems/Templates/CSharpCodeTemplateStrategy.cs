using System;
using System.Linq;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    internal sealed class CSharpCodeTemplateStrategy : ILanguageCodeTemplateStrategy
    {
        public Language Language { get { return Language.CSharp; } }

        public string Generate(FunctionSignature signature)
        {
            if (signature == null) throw new ArgumentNullException("signature");

            var methodName = ToPascalCase(signature.Name);
            var returnType = MapType(signature.ReturnType);
            var parameters = string.Join(", ", signature.Parameters.Select(p => MapType(p.Type) + " " + p.Name));

            return string.Join("\n", new[]
            {
                "public class Solution {",
                "    public " + returnType + " " + methodName + "(" + parameters + ") {",
                "        // TODO: Viết lời giải của bạn ở đây",
                "    }",
                "}"
            });
        }

        private static string ToPascalCase(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        private static string MapType(SignatureType type)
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
    }
}
