using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using Newtonsoft.Json.Linq;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>
    /// The single BR-24 function signature parser, shared by F-14 (code templates) and F-24 (judge driver).
    /// Input: <c>{"name":"twoSum","params":[{"name":"nums","type":"int[]"},{"name":"target","type":"int"}],"returns":"int[]"}</c>.
    /// <list type="bullet">
    /// <item>Strict RFC 8259 JSON (see <see cref="StrictJson"/>); root object with exactly the keys
    /// <c>name</c>, <c>params</c>, <c>returns</c>; each parameter has exactly <c>name</c> and <c>type</c>; all are JSON strings except <c>params</c> (array).</item>
    /// <item><see cref="MinParameters"/>..<see cref="MaxParameters"/> parameters (1..10, decided 2026-12); names follow
    /// <see cref="IdentifierRules"/>; parameter names are distinct and differ from the function name.</item>
    /// <item>Types (parameters and return) are one of the 7 <see cref="SignatureType"/> values.</item>
    /// <item>Length is measured like the Domain stores it: on the trimmed text (<c>Guard.RequiredTrimmed</c>),
    /// at most <see cref="Problem.MaxFunctionSignatureLength"/> characters.</item>
    /// </list>
    /// Stateless and thread-safe (registered as a singleton).
    /// </summary>
    public sealed class FunctionSignatureParser
    {
        public const int MinParameters = 1;

        public const int MaxParameters = 10;

        private const string Prefix = "Chữ ký hàm không hợp lệ: ";

        private const string SupportedTypes = "int, long, double, bool, string, int[], string[]";

        private const string ExpectedShape = "{\"name\": \"tenHam\", \"params\": [{\"name\": \"x\", \"type\": \"int\"}], \"returns\": \"int\"}";

        /// <summary>Parses and validates <paramref name="json"/>. Failure: <see cref="SignatureErrorCodes.SignatureInvalid"/>.</summary>
        public Result<FunctionSignature> Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Fail("chưa nhập chữ ký hàm");

            // Same measure as Problem (Guard.RequiredTrimmed stores and checks the trimmed value).
            if (json.Trim().Length > Problem.MaxFunctionSignatureLength)
            {
                return Fail("dài quá " + Problem.MaxFunctionSignatureLength.ToString(CultureInfo.InvariantCulture) + " ký tự");
            }

            JToken root;
            string error;
            if (!StrictJson.TryParse(json, out root, out error)) return Fail("JSON không hợp lệ, " + error);

            var obj = root as JObject;
            if (obj == null) return Fail("phải là một object JSON dạng " + ExpectedShape);

            error = CheckKeys(obj, "chữ ký hàm", "name", "params", "returns");
            if (error != null) return Fail(error);

            string functionName;
            error = ReadString(obj, "name", "\"name\" của hàm", out functionName);
            if (error != null) return Fail(error);
            error = IdentifierRules.Check(functionName);
            if (error != null) return Fail("tên hàm '" + SignatureText.Shorten(functionName) + "' " + error);

            List<FunctionParameter> parameters;
            error = ReadParameters(obj.Property("params", StringComparison.Ordinal).Value, functionName, out parameters);
            if (error != null) return Fail(error);

            string returnName;
            error = ReadString(obj, "returns", "\"returns\"", out returnName);
            if (error != null) return Fail(error);
            SignatureType returnType;
            if (!SignatureTypeNames.TryParse(returnName, out returnType))
            {
                return Fail("kiểu trả về '" + SignatureText.Shorten(returnName) + "' không được hỗ trợ. Kiểu hỗ trợ: " + SupportedTypes);
            }

            return Result<FunctionSignature>.Success(new FunctionSignature(functionName, parameters, returnType));
        }

        /// <summary>The <c>params</c> array: 1..10 entries, distinct names, none equal to the function name.</summary>
        private static string ReadParameters(JToken token, string functionName, out List<FunctionParameter> parameters)
        {
            parameters = null;
            var array = token as JArray;
            if (array == null) return "\"params\" phải là một mảng JSON";
            if (array.Count < MinParameters) return "hàm cần ít nhất " + MinParameters.ToString(CultureInfo.InvariantCulture) + " tham số";
            if (array.Count > MaxParameters) return "hàm có tối đa " + MaxParameters.ToString(CultureInfo.InvariantCulture) + " tham số";

            var result = new List<FunctionParameter>(array.Count);
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < array.Count; i++)
            {
                FunctionParameter parameter;
                var error = ReadParameter(array[i], i, out parameter);
                if (error != null) return error;

                if (string.Equals(parameter.Name, functionName, StringComparison.Ordinal))
                {
                    return "tên tham số '" + parameter.Name + "' trùng với tên hàm";
                }
                if (!names.Add(parameter.Name)) return "tên tham số '" + parameter.Name + "' bị lặp";

                result.Add(parameter);
            }

            parameters = result;
            return null;
        }

        /// <summary>One <c>{"name": ..., "type": ...}</c> entry at zero-based <paramref name="index"/>.</summary>
        private static string ReadParameter(JToken token, int index, out FunctionParameter parameter)
        {
            parameter = null;
            var where = "tham số thứ " + (index + 1).ToString(CultureInfo.InvariantCulture);
            var obj = token as JObject;
            if (obj == null) return where + " phải là object dạng {\"name\": \"x\", \"type\": \"int\"}";

            var error = CheckKeys(obj, where, "name", "type");
            if (error != null) return error;

            string name;
            error = ReadString(obj, "name", "\"name\" của " + where, out name);
            if (error != null) return error;
            error = IdentifierRules.Check(name);
            if (error != null) return "tên " + where + " ('" + SignatureText.Shorten(name) + "') " + error;

            string typeName;
            error = ReadString(obj, "type", "\"type\" của tham số '" + name + "'", out typeName);
            if (error != null) return error;
            SignatureType type;
            if (!SignatureTypeNames.TryParse(typeName, out type))
            {
                return "kiểu '" + SignatureText.Shorten(typeName) + "' không được hỗ trợ ở tham số '" + name + "'. Kiểu hỗ trợ: " + SupportedTypes;
            }

            parameter = new FunctionParameter(name, type);
            return null;
        }

        /// <summary>Exactly the given keys: reports the first unknown key, then the first missing one.</summary>
        private static string CheckKeys(JObject obj, string where, params string[] allowed)
        {
            foreach (var property in obj.Properties())
            {
                if (!allowed.Contains(property.Name, StringComparer.Ordinal))
                {
                    return where + " có khóa không được phép \"" + SignatureText.Shorten(property.Name) + "\" (chỉ dùng " + string.Join(", ", allowed.Select(k => "\"" + k + "\"")) + ")";
                }
            }

            foreach (var key in allowed)
            {
                if (obj.Property(key, StringComparison.Ordinal) == null) return where + " thiếu khóa \"" + key + "\"";
            }

            return null;
        }

        private static string ReadString(JObject obj, string key, string what, out string value)
        {
            value = null;
            var token = obj.Property(key, StringComparison.Ordinal).Value;
            if (token.Type != JTokenType.String) return what + " phải là chuỗi JSON (trong nháy kép)";
            value = (string)token;
            return null;
        }

        private static Result<FunctionSignature> Fail(string detail)
        {
            return Result<FunctionSignature>.Failure(Error.Validation(SignatureErrorCodes.SignatureInvalid, Prefix + detail + "."));
        }
    }
}
