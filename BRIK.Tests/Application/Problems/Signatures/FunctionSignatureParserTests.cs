using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using BRIK.Application.Problems.Signatures;
using Xunit;

namespace BRIK.Tests.Application.Problems.Signatures
{
    public class FunctionSignatureParserTests
    {
        private const string TwoSum = "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private readonly FunctionSignatureParser _parser = new FunctionSignatureParser();

        private static string Json(string name, string paramsJson, string returns)
        {
            return "{\"name\":\"" + name + "\",\"params\":" + paramsJson + ",\"returns\":\"" + returns + "\"}";
        }

        private static string OneParam(string paramName, string type)
        {
            return "[{\"name\":\"" + paramName + "\",\"type\":\"" + type + "\"}]";
        }

        private void AssertInvalid(string json)
        {
            var result = _parser.Parse(json);
            Assert.True(result.IsFailure, "Expected failure for: " + json);
            Assert.Equal(SignatureErrorCodes.SignatureInvalid, result.Error.Code);
            Assert.StartsWith("Chữ ký hàm không hợp lệ", result.Error.Message);
        }

        // ---------- OK ----------

        [Fact]
        public void Parse_TwoSumSample_ReturnsSignature()
        {
            var result = _parser.Parse(TwoSum);

            Assert.True(result.IsSuccess);
            var sig = result.Value;
            Assert.Equal("twoSum", sig.Name);
            Assert.Equal(SignatureType.IntArray, sig.ReturnType);
            Assert.Equal(2, sig.Parameters.Count);
            Assert.Equal("nums", sig.Parameters[0].Name);
            Assert.Equal(SignatureType.IntArray, sig.Parameters[0].Type);
            Assert.Equal("target", sig.Parameters[1].Name);
            Assert.Equal(SignatureType.Int, sig.Parameters[1].Type);
            Assert.Equal("twoSum(int[] nums, int target) -> int[]", sig.ToString());
        }

        [Fact]
        public void Parse_EmptyParams_Fails_WithMinimumParameterMessage()
        {
            AssertInvalid(Json("getAnswer", "[]", "int"));
            Assert.Contains("ít nhất 1 tham số", _parser.Parse(Json("getAnswer", "[]", "int")).Error.Message);
        }

        [Fact]
        public void Parse_ExactlyOneParameter_Succeeds()
        {
            var result = _parser.Parse(Json("f", OneParam("a", "int"), "int"));
            Assert.True(result.IsSuccess);
            Assert.Equal(1, FunctionSignatureParser.MinParameters);
        }

        [Fact]
        public void Parse_TenParameters_Succeeds_AndKeepsOrder()
        {
            var ps = string.Join(",", Enumerable.Range(1, FunctionSignatureParser.MaxParameters).Select(i => "{\"name\":\"p" + i + "\",\"type\":\"int\"}"));

            var result = _parser.Parse(Json("f", "[" + ps + "]", "int"));

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value.Parameters.Count);
            Assert.Equal("p1", result.Value.Parameters[0].Name);
            Assert.Equal("p10", result.Value.Parameters[9].Name);
        }

        [Fact]
        public void Parse_ElevenParameters_Fails()
        {
            var ps = string.Join(",", Enumerable.Range(1, 11).Select(i => "{\"name\":\"p" + i + "\",\"type\":\"int\"}"));

            AssertInvalid(Json("f", "[" + ps + "]", "int"));
        }

        [Fact]
        public void MaxParameters_IsTen()
        {
            Assert.Equal(10, FunctionSignatureParser.MaxParameters);
        }

        [Fact]
        public void Parse_NameOf50Chars_Succeeds()
        {
            var result = _parser.Parse(Json(new string('a', 50), OneParam("a", "int"), "int"));

            Assert.True(result.IsSuccess);
            Assert.Equal(50, result.Value.Name.Length);
        }

        [Fact]
        public void Parse_NameOf51Chars_Fails()
        {
            AssertInvalid(Json(new string('a', 51), OneParam("a", "int"), "int"));
        }

        [Fact]
        public void Parse_ParameterNameOf51Chars_Fails()
        {
            AssertInvalid(Json("f", OneParam(new string('a', 51), "int"), "int"));
        }

        [Fact]
        public void Parse_WhitespaceAroundObject_Succeeds()
        {
            Assert.True(_parser.Parse("  \r\n\t " + TwoSum + " \t\r\n ").IsSuccess);
        }

        [Fact]
        public void Parse_WhitespaceInsideStructure_Succeeds()
        {
            var json = "{ \"name\" : \"f\" ,\n \"params\" : [ { \"name\" : \"a\" , \"type\" : \"int\" } ] ,\r\n \"returns\" : \"bool\" }";
            Assert.True(_parser.Parse(json).IsSuccess);
        }

        [Fact]
        public void Parse_KeyOrderIsFree()
        {
            var json = "{\"returns\":\"int\",\"params\":[{\"type\":\"int\",\"name\":\"a\"}],\"name\":\"f\"}";
            var result = _parser.Parse(json);
            Assert.True(result.IsSuccess);
            Assert.Equal("f(int a) -> int", result.Value.ToString());
        }

        [Theory]
        [InlineData("int", SignatureType.Int)]
        [InlineData("long", SignatureType.Long)]
        [InlineData("double", SignatureType.Double)]
        [InlineData("bool", SignatureType.Bool)]
        [InlineData("string", SignatureType.String)]
        [InlineData("int[]", SignatureType.IntArray)]
        [InlineData("string[]", SignatureType.StringArray)]
        public void Parse_AllSevenTypes_AcceptedAsReturnAndParameter(string name, SignatureType expected)
        {
            var result = _parser.Parse(Json("f", OneParam("a", name), name));

            Assert.True(result.IsSuccess);
            Assert.Equal(expected, result.Value.ReturnType);
            Assert.Equal(expected, result.Value.Parameters[0].Type);
        }

        [Theory]
        [InlineData("String", false)]
        [InlineData("List", false)]
        [InlineData("Int", true)]
        [InlineData("Bool", true)]
        [InlineData("Double", true)]
        public void Parse_FunctionNameReservedCheckIsCaseSensitive(string name, bool valid)
        {
            // "String"/"List" are in the reserved list explicitly (names used by generated code); "Int"/"Bool" are not.
            var result = _parser.Parse(Json(name, OneParam("x", "int"), "int"));

            Assert.Equal(valid, result.IsSuccess);
        }

        [Theory]
        [InlineData("Int")]
        [InlineData("Bool")]
        public void Parse_IntAndBoolAsNames_AreValid(string name)
        {
            Assert.True(_parser.Parse(Json(name, OneParam("x", "int"), "int")).IsSuccess);
            Assert.True(_parser.Parse(Json("f", OneParam(name, "int"), "int")).IsSuccess);
        }

        [Fact]
        public void Parse_SignatureLengthExactly2000_Succeeds()
        {
            var json = TwoSum + new string(' ', 2000 - TwoSum.Length);
            Assert.Equal(2000, json.Length);

            Assert.True(_parser.Parse(json).IsSuccess);
        }

        [Fact]
        public void Parse_SignatureLength2001_Fails()
        {
            // pad with non-whitespace (inside a string) so Trim() does not shorten it
            var json = Json("f", OneParam("a", "int"), "int");
            json = json.Replace("\"name\":\"f\"", "\"name\":\"f\"");
            var padded = "{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"type\":\"int\"}],\"returns\":\"int\",\"x\":\"" ;
            padded += new string('z', 2001 - padded.Length - 2) + "\"}";
            Assert.Equal(2001, padded.Length);

            var result = _parser.Parse(padded);
            Assert.True(result.IsFailure);
            Assert.Contains("dài quá 2000", result.Error.Message);
        }

        [Fact]
        public void Parse_ShortSignatureWith3000TrailingSpaces_Succeeds()
        {
            var core = Json("f", OneParam("a", "int"), "int");

            Assert.True(_parser.Parse(core + new string(' ', 3000)).IsSuccess);
        }

        [Fact]
        public void Parse_ShortSignatureWithLeadingAndTrailingWhitespaceBeyondLimit_Succeeds()
        {
            var core = Json("f", OneParam("a", "int"), "int");
            Assert.True(_parser.Parse(new string('\n', 1500) + core + new string('\t', 1500)).IsSuccess);
        }

        [Theory]
        [InlineData("len")]
        [InlineData("str")]
        [InlineData("input")]
        [InlineData("printf")]
        [InlineData("stdin")]
        [InlineData("size_t")]
        [InlineData("INT_MAX")]
        [InlineData("EOF")]
        [InlineData("Math")]
        [InlineData("ToString")]
        [InlineData("Linq")]
        [InlineData("math")]
        public void Parse_BuiltinOrLibraryNames_AreRejected_AsFunctionAndParameterName(string name)
        {
            AssertInvalid(Json(name, OneParam("a", "int"), "int"));
            AssertInvalid(Json("f", OneParam(name, "int"), "int"));
        }

        // ---------- FAIL: input text ----------

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\r\n\t")]
        public void Parse_NullOrBlank_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("42")]
        [InlineData("\"twoSum\"")]
        [InlineData("null")]
        [InlineData("true")]
        public void Parse_RootIsNotObject_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Fact]
        public void Parse_SingleQuotes_Fails()
        {
            AssertInvalid("{'name':'f','params':[],'returns':'int'}");
        }

        [Fact]
        public void Parse_UnquotedKeys_Fails()
        {
            AssertInvalid("{name:\"f\",params:[],returns:\"int\"}");
        }

        [Theory]
        [InlineData("{\"name\":\"f\",/*c*/\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"} // note")]
        [InlineData("// c\n{\"name\":\"f\",\"params\":[],\"returns\":\"int\"}")]
        public void Parse_Comments_Fail(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\",}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"type\":\"int\"},],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"type\":\"int\",}],\"returns\":\"int\"}")]
        public void Parse_TrailingCommas_Fail(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"} x")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"}{}")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"},")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"")]
        public void Parse_TrailingContentOrTruncated_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Fact]
        public void Parse_LeadingNonBreakingSpace_Fails()
        {
            AssertInvalid(" " + TwoSum);
        }

        [Fact]
        public void Parse_NonBreakingSpaceBetweenTokens_Fails()
        {
            AssertInvalid("{\"name\":\"f\", \"params\":[],\"returns\":\"int\"}");
        }

        [Fact]
        public void Parse_LeadingBom_Fails()
        {
            AssertInvalid("﻿" + TwoSum);
        }

        [Fact]
        public void Parse_NaNValue_Fails()
        {
            AssertInvalid("{\"name\":\"f\",\"params\":[],\"returns\":NaN}");
        }

        [Fact]
        public void Parse_DuplicateKey_Fails()
        {
            AssertInvalid("{\"name\":\"f\",\"name\":\"g\",\"params\":[],\"returns\":\"int\"}");
        }

        [Fact]
        public void Parse_DuplicateKeyInParameter_Fails()
        {
            AssertInvalid("{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"name\":\"b\",\"type\":\"int\"}],\"returns\":\"int\"}");
        }

        // ---------- FAIL: shape ----------

        [Fact]
        public void Parse_ExtraTopLevelKey_Fails()
        {
            AssertInvalid("{\"name\":\"f\",\"params\":[],\"returns\":\"int\",\"extra\":1}");
        }

        [Theory]
        [InlineData("{\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[]}")]
        [InlineData("{}")]
        public void Parse_MissingTopLevelKey_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"Name\":\"f\",\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"Params\":[],\"returns\":\"int\"}")]
        public void Parse_KeysAreCaseSensitive(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"name\":\"f\",\"params\":{},\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":\"int\",\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":null,\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":5,\"returns\":\"int\"}")]
        public void Parse_ParamsNotArray_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"name\":\"f\",\"params\":[\"int a\"],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[5],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[null],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[[]],\"returns\":\"int\"}")]
        public void Parse_ParamElementNotObject_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"type\":\"int\",\"x\":1}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"a\"}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"type\":\"int\"}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{}],\"returns\":\"int\"}")]
        public void Parse_ParamExtraOrMissingKey_Fails(string json)
        {
            AssertInvalid(json);
        }

        [Theory]
        [InlineData("{\"name\":1,\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":null,\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":true,\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":[\"f\"],\"params\":[],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":1,\"type\":\"int\"}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":null,\"type\":\"int\"}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"type\":1}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"a\",\"type\":null}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":1}")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":null}")]
        public void Parse_NameTypeOrReturnsNotString_Fails(string json)
        {
            AssertInvalid(json);
        }

        // ---------- FAIL: types ----------

        [Theory]
        [InlineData("float")]
        [InlineData("Int")]
        [InlineData("INT")]
        [InlineData(" int")]
        [InlineData("int ")]
        [InlineData("int[][]")]
        [InlineData("void")]
        [InlineData("")]
        [InlineData("double[]")]
        [InlineData("bool[]")]
        [InlineData("List<int>")]
        [InlineData("int []")]
        public void Parse_UnsupportedParameterType_Fails(string type)
        {
            AssertInvalid(Json("f", OneParam("a", type), "int"));
        }

        [Theory]
        [InlineData("float")]
        [InlineData("Int")]
        [InlineData(" int")]
        [InlineData("int[][]")]
        [InlineData("void")]
        [InlineData("")]
        public void Parse_UnsupportedReturnType_Fails(string type)
        {
            AssertInvalid(Json("f", OneParam("a", "int"), type));
        }

        // ---------- FAIL: identifiers ----------

        [Theory]
        [InlineData("_f")]
        [InlineData("a__b")]
        [InlineData("1a")]
        [InlineData("f-x")]
        [InlineData("f(){}")]
        [InlineData("f\\n")]            // JSON escape: trailing line feed
        [InlineData("f\\u0000")]
        [InlineData("a b")]
        [InlineData("f$")]
        [InlineData("tên")]
        [InlineData("")]
        [InlineData("class")]
        [InlineData("True")]
        [InlineData("None")]
        [InlineData("main")]
        [InlineData("Solution")]
        [InlineData("self")]
        [InlineData("string")]
        [InlineData("vector")]
        [InlineData("value")]
        [InlineData("int")]
        [InlineData("def")]
        [InlineData("template")]
        public void Parse_InvalidFunctionName_Fails(string name)
        {
            AssertInvalid(Json(name, OneParam("a", "int"), "int"));
        }

        [Theory]
        [InlineData("_a")]
        [InlineData("a__b")]
        [InlineData("1a")]
        [InlineData("a-b")]
        [InlineData("a\\n")]
        [InlineData("class")]
        [InlineData("self")]
        [InlineData("value")]
        [InlineData("None")]
        [InlineData("")]
        public void Parse_InvalidParameterName_Fails(string name)
        {
            AssertInvalid(Json("f", OneParam(name, "int"), "int"));
        }

        [Fact]
        public void Parse_NameWithSingleUnderscoreInside_Succeeds()
        {
            Assert.True(_parser.Parse(Json("two_sum", OneParam("a_1", "int"), "int")).IsSuccess);
        }

        [Fact]
        public void Parse_DuplicateParameterNames_Fails()
        {
            var ps = "[{\"name\":\"a\",\"type\":\"int\"},{\"name\":\"a\",\"type\":\"long\"}]";
            AssertInvalid(Json("f", ps, "int"));
        }

        [Fact]
        public void Parse_ParameterNamedLikeFunction_Fails()
        {
            AssertInvalid(Json("f", OneParam("f", "int"), "int"));
        }

        [Fact]
        public void Parse_ParameterNamesDifferingOnlyByCase_AreDistinct()
        {
            var ps = "[{\"name\":\"a\",\"type\":\"int\"},{\"name\":\"A\",\"type\":\"int\"}]";
            Assert.True(_parser.Parse(Json("f", ps, "int")).IsSuccess);
        }

        // ---------- misc ----------

        [Fact]
        public void Parse_Failure_MessageEndsWithPeriod_AndIsValidationError()
        {
            var result = _parser.Parse(null);

            Assert.True(result.IsFailure);
            Assert.EndsWith(".", result.Error.Message);
        }

        [Fact]
        public void Parse_ResultParameters_IsImmutableView()
        {
            var sig = _parser.Parse(TwoSum).Value;

            Assert.False(sig.Parameters is System.Collections.Generic.IList<FunctionParameter> list && !list.IsReadOnly);
        }

        [Fact]
        public void Parse_SameInstanceUsedConcurrently_GivesStableResults()
        {
            var results = new ConcurrentBag<string>();
            var failures = new ConcurrentBag<string>();

            Parallel.For(0, 400, i =>
            {
                var ok = _parser.Parse(TwoSum);
                results.Add(ok.IsSuccess ? ok.Value.ToString() : "FAIL");
                var bad = _parser.Parse("{\"name\":\"f\"}");
                failures.Add(bad.IsFailure ? bad.Error.Code : "SUCCESS");
            });

            Assert.Equal(400, results.Count);
            Assert.All(results, r => Assert.Equal("twoSum(int[] nums, int target) -> int[]", r));
            Assert.All(failures, f => Assert.Equal(SignatureErrorCodes.SignatureInvalid, f));
        }

        // ---------- SignatureTypeNames ----------

        [Theory]
        [InlineData(SignatureType.Int, "int", false)]
        [InlineData(SignatureType.Long, "long", false)]
        [InlineData(SignatureType.Double, "double", false)]
        [InlineData(SignatureType.Bool, "bool", false)]
        [InlineData(SignatureType.String, "string", false)]
        [InlineData(SignatureType.IntArray, "int[]", true)]
        [InlineData(SignatureType.StringArray, "string[]", true)]
        public void SignatureTypeNames_RoundTrip_AndIsArray(SignatureType type, string name, bool isArray)
        {
            Assert.Equal(name, SignatureTypeNames.ToName(type));
            SignatureType parsed;
            Assert.True(SignatureTypeNames.TryParse(name, out parsed));
            Assert.Equal(type, parsed);
            Assert.Equal(isArray, SignatureTypeNames.IsArray(type));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Int")]
        [InlineData(" int")]
        [InlineData("float")]
        [InlineData("int[][]")]
        public void SignatureTypeNames_TryParse_RejectsUnknown(string name)
        {
            SignatureType parsed;
            Assert.False(SignatureTypeNames.TryParse(name, out parsed));
        }

        [Fact]
        public void SignatureTypeNames_ToName_UnknownEnum_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SignatureTypeNames.ToName((SignatureType)99));
        }

        // ---------- SignatureText.Shorten (internal) ----------

        [Fact]
        public void Shorten_NullOrEmpty_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, SignatureText.Shorten(null));
            Assert.Equal(string.Empty, SignatureText.Shorten(string.Empty));
        }

        [Fact]
        public void Shorten_PrintableAscii_Unchanged()
        {
            Assert.Equal("abc XYZ ~!", SignatureText.Shorten("abc XYZ ~!"));
        }

        [Fact]
        public void Shorten_DiacriticsAndBidiAndControl_BecomeQuestionMarks()
        {
            Assert.Equal("t?n", SignatureText.Shorten("t\u00EAn"));
            Assert.Equal("a?b", SignatureText.Shorten("a\u202Eb"));
            Assert.Equal("a?b", SignatureText.Shorten("a\nb"));
            Assert.Equal("?", SignatureText.Shorten("\u007F"));
            Assert.Equal("?", SignatureText.Shorten("\u00E9"));
        }

        [Fact]
        public void Shorten_SurrogatePair_IsOneQuestionMark()
        {
            Assert.Equal("a?b", SignatureText.Shorten("a\uD83D\uDE00b"));
        }

        [Fact]
        public void Shorten_LoneSurrogate_IsOneQuestionMark()
        {
            Assert.Equal("a?b", SignatureText.Shorten("a\uD800b"));
            Assert.Equal("?", SignatureText.Shorten("\uDC00"));
        }

        [Fact]
        public void Shorten_Exactly40Chars_NoEllipsis()
        {
            Assert.Equal(new string('a', 40), SignatureText.Shorten(new string('a', 40)));
        }

        [Fact]
        public void Shorten_41Chars_Cut_WithEllipsis()
        {
            Assert.Equal(new string('a', 40) + "\u2026", SignatureText.Shorten(new string('a', 41)));
        }

        [Fact]
        public void Shorten_PairsAtTheCutPoint_AreNeverSplit()
        {
            var emoji = "\uD83D\uDE00";
            var text = new string('a', 39) + emoji + "tail";

            var shortened = SignatureText.Shorten(text);

            Assert.Equal(new string('a', 39) + "?\u2026", shortened);
            Assert.True(shortened.IndexOf(emoji[0]) < 0);
        }

        [Fact]
        public void Shorten_ManyEmoji_Counts40Characters()
        {
            var text = string.Concat(Enumerable.Repeat("\uD83D\uDE00", 50));

            Assert.Equal(new string('?', 40) + "\u2026", SignatureText.Shorten(text));
        }

        [Fact]
        public void Parse_NonAsciiNameEcho_IsAsciiOnly()
        {
            var result = _parser.Parse(Json("t\u00EAn\u202E", OneParam("a", "int"), "int"));

            Assert.True(result.IsFailure);
            Assert.True(result.Error.Message.IndexOf((char)0x202E) < 0);
            Assert.Contains("'t?n?'", result.Error.Message);
        }
    }
}
