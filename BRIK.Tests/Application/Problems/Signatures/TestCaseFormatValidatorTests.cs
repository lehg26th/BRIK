using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Problems.Signatures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Application.Problems.Signatures
{
    public class TestCaseFormatValidatorTests
    {
        private readonly FunctionSignatureParser _parser = new FunctionSignatureParser();
        private readonly TestCaseFormatValidator _validator = new TestCaseFormatValidator();

        private FunctionSignature Make(string paramsJson, string returns)
        {
            var result = _parser.Parse("{\"name\":\"f\",\"params\":" + paramsJson + ",\"returns\":\"" + returns + "\"}");
            Assert.True(result.IsSuccess, "Test signature must parse");
            return result.Value;
        }

        private FunctionSignature OneParam(string type)
        {
            return Make("[{\"name\":\"x\",\"type\":\"" + type + "\"}]", "int");
        }

        private FunctionSignature Returning(string type)
        {
            return Make("[{\"name\":\"x\",\"type\":\"int\"}]", type);
        }

        private FunctionSignature TwoSum()
        {
            return Make("[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}]", "int[]");
        }

        private FunctionSignature MultiType()
        {
            return Make(
                "[{\"name\":\"a\",\"type\":\"long\"},{\"name\":\"b\",\"type\":\"double\"},{\"name\":\"flag\",\"type\":\"bool\"},{\"name\":\"s\",\"type\":\"string\"},{\"name\":\"arr\",\"type\":\"string[]\"}]",
                "int");
        }

        private void AssertInputOk(FunctionSignature sig, string input)
        {
            var r = _validator.ValidateInput(sig, input);
            Assert.True(r.IsSuccess, "Expected OK for input: [" + input + "] but got: " + (r.Error == null ? "" : r.Error.Message));
        }

        private BRIK.Application.Common.Error AssertInputFails(FunctionSignature sig, string input)
        {
            var r = _validator.ValidateInput(sig, input);
            Assert.True(r.IsFailure, "Expected failure for input: [" + input + "]");
            Assert.Equal(SignatureErrorCodes.TestCaseInvalidInput, r.Error.Code);
            return r.Error;
        }

        private void AssertOutputOk(FunctionSignature sig, string output)
        {
            var r = _validator.ValidateExpectedOutput(sig, output);
            Assert.True(r.IsSuccess, "Expected OK for output: [" + output + "] but got: " + (r.Error == null ? "" : r.Error.Message));
        }

        private void AssertOutputFails(FunctionSignature sig, string output)
        {
            var r = _validator.ValidateExpectedOutput(sig, output);
            Assert.True(r.IsFailure, "Expected failure for output: [" + output + "]");
            Assert.Equal(SignatureErrorCodes.TestCaseInvalidExpectedOutput, r.Error.Code);
        }

        // ================= ValidateInput: line handling =================

        [Theory]
        [InlineData("[2,7,11,15]\n9")]
        [InlineData("[2,7,11,15]\r\n9")]
        [InlineData("[2,7,11,15]\r9")]
        [InlineData("[2,7,11,15]\n9\n")]
        [InlineData("[2,7,11,15]\n9\r\n")]
        [InlineData("[2,7,11,15]\n9\n\n\n")]
        [InlineData("[2,7,11,15]\n9\n   \n\t\n")]
        [InlineData("[2,7,11,15]\n9   ")]
        [InlineData("  [2,7,11,15]  \n\t9\t")]
        [InlineData("[ 2 , 7 ,\t11 , 15 ]\n9")]
        [InlineData("[]\n0")]
        public void ValidateInput_TwoSum_AcceptedForms(string input)
        {
            AssertInputOk(TwoSum(), input);
        }

        [Fact]
        public void ValidateInput_BlankLineInTheMiddle_Fails_AndNamesTheLine()
        {
            var error = AssertInputFails(TwoSum(), "[2,7]\n\n9");

            Assert.Contains("dòng 2", error.Message);
        }

        [Fact]
        public void ValidateInput_WhitespaceOnlyLineInTheMiddle_Fails()
        {
            AssertInputFails(TwoSum(), "[2,7]\n   \n9");
        }

        [Theory]
        [InlineData("[2,7]")]
        [InlineData("[2,7]\n")]
        [InlineData("9")]
        public void ValidateInput_TooFewLines_Fails(string input)
        {
            AssertInputFails(TwoSum(), input);
        }

        [Theory]
        [InlineData("[2,7]\n9\n1")]
        [InlineData("[2,7]\n9\n[1]")]
        [InlineData("[2,7]\n9\n1\n")]
        public void ValidateInput_TooManyLines_Fails(string input)
        {
            AssertInputFails(TwoSum(), input);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\n\n")]
        public void ValidateInput_EmptyOrNullWithParameters_Fails(string input)
        {
            AssertInputFails(TwoSum(), input);
        }

        [Fact]
        public void ValidateInput_NullSignature_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _validator.ValidateInput(null, "1"));
        }

        [Fact]
        public void ValidateExpectedOutput_NullSignature_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _validator.ValidateExpectedOutput(null, "1"));
        }

        // ================= ValidateInput: int =================

        [Theory]
        [InlineData("0")]
        [InlineData("-0")]
        [InlineData("9")]
        [InlineData("-1")]
        [InlineData("2147483647")]
        [InlineData("-2147483648")]
        public void ValidateInput_Int_Accepted(string value)
        {
            AssertInputOk(OneParam("int"), value);
        }

        [Theory]
        [InlineData("2147483648")]
        [InlineData("-2147483649")]
        [InlineData("99999999999999999999")]
        [InlineData("-99999999999999999999")]
        [InlineData("9.0")]
        [InlineData("1e3")]
        [InlineData("1E3")]
        [InlineData("0.5")]
        [InlineData("-0.0")]
        [InlineData("\"9\"")]
        [InlineData("true")]
        [InlineData("null")]
        [InlineData("[9]")]
        [InlineData("{\"a\":1}")]
        public void ValidateInput_Int_Rejected(string value)
        {
            AssertInputFails(OneParam("int"), value);
        }

        // ================= ValidateInput: long =================

        [Theory]
        [InlineData("9223372036854775807")]
        [InlineData("-9223372036854775808")]
        [InlineData("2147483648")]
        [InlineData("0")]
        [InlineData("-0")]
        public void ValidateInput_Long_Accepted(string value)
        {
            AssertInputOk(OneParam("long"), value);
        }

        [Theory]
        [InlineData("9223372036854775808")]
        [InlineData("-9223372036854775809")]
        [InlineData("99999999999999999999")]
        [InlineData("1.0")]
        [InlineData("1e3")]
        [InlineData("\"1\"")]
        [InlineData("null")]
        public void ValidateInput_Long_Rejected(string value)
        {
            AssertInputFails(OneParam("long"), value);
        }

        // ================= ValidateInput: double =================

        [Theory]
        [InlineData("1.5")]
        [InlineData("-1.5")]
        [InlineData("1e308")]
        [InlineData("-1e308")]
        [InlineData("1E-5")]
        [InlineData("0")]
        [InlineData("-0")]
        [InlineData("-0.0")]
        [InlineData("3")]
        [InlineData("9223372036854775808")]
        [InlineData("99999999999999999999")]
        public void ValidateInput_Double_Accepted(string value)
        {
            AssertInputOk(OneParam("double"), value);
        }

        [Theory]
        [InlineData("1e400")]
        [InlineData("-1e400")]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("-Infinity")]
        [InlineData(".5")]
        [InlineData("1.")]
        [InlineData("1e")]
        [InlineData("\"1.5\"")]
        [InlineData("true")]
        [InlineData("null")]
        public void ValidateInput_Double_Rejected(string value)
        {
            AssertInputFails(OneParam("double"), value);
        }

        [Fact]
        public void ValidateInput_Double_IntegerLiteralBeyondDoubleRange_Fails()
        {
            AssertInputFails(OneParam("double"), "1" + new string('0', 400));
        }

        // ================= ValidateInput: bool =================

        [Theory]
        [InlineData("true")]
        [InlineData("false")]
        public void ValidateInput_Bool_Accepted(string value)
        {
            AssertInputOk(OneParam("bool"), value);
        }

        [Theory]
        [InlineData("True")]
        [InlineData("FALSE")]
        [InlineData("1")]
        [InlineData("0")]
        [InlineData("\"true\"")]
        [InlineData("null")]
        [InlineData("tru")]
        [InlineData("truee")]
        public void ValidateInput_Bool_Rejected(string value)
        {
            AssertInputFails(OneParam("bool"), value);
        }

        // ================= ValidateInput: string =================

        [Theory]
        [InlineData("\"\"")]
        [InlineData("\"abc\"")]
        [InlineData("\"a b\"")]
        [InlineData("\"2024-01-01T00:00:00Z\"")]
        [InlineData("\"/Date(1)/\"")]
        [InlineData("\"tiếng Việt\"")]
        [InlineData("\"\uD83D\uDE00\"")]
        [InlineData("\"\\uD83D\\uDE00\"")]
        [InlineData("\"line\\nbreak\\ttab\\\\ \\\" \\/\"")]
        [InlineData("\"\\u0041\"")]
        public void ValidateInput_String_Accepted(string value)
        {
            AssertInputOk(OneParam("string"), value);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("'abc'")]
        [InlineData("1")]
        [InlineData("true")]
        [InlineData("null")]
        [InlineData("[\"a\"]")]
        [InlineData("\"unterminated")]
        [InlineData("\"a\tb\"")]          // raw tab inside a string
        [InlineData("\"\\uD800\"")]        // lone high surrogate
        [InlineData("\"\\uDC00\"")]        // lone low surrogate
        [InlineData("\"\\uD800\\u0041\"")]
        [InlineData("\"\\x41\"")]
        [InlineData("\"\\u12\"")]
        [InlineData("\"\\q\"")]
        public void ValidateInput_String_Rejected(string value)
        {
            AssertInputFails(OneParam("string"), value);
        }

        [Fact]
        public void ValidateInput_String_RawLoneSurrogate_Fails()
        {
            AssertInputFails(OneParam("string"), "\"\uD800\"");
        }

        // ================= ValidateInput: arrays =================

        [Theory]
        [InlineData("[]")]
        [InlineData("[ ]")]
        [InlineData("[1]")]
        [InlineData("[1,2,3]")]
        [InlineData("[ -0 , -2147483648 , 2147483647 ]")]
        public void ValidateInput_IntArray_Accepted(string value)
        {
            AssertInputOk(OneParam("int[]"), value);
        }

        [Theory]
        [InlineData("[1,2,]")]
        [InlineData("[,1]")]
        [InlineData("[1,,2]")]
        [InlineData("[01]")]
        [InlineData("[0x1F]")]
        [InlineData("[.5]")]
        [InlineData("[1.]")]
        [InlineData("[1.0]")]
        [InlineData("[1e3]")]
        [InlineData("[2147483648]")]
        [InlineData("[-2147483649]")]
        [InlineData("[-Infinity]")]
        [InlineData("[NaN]")]
        [InlineData("[undefined]")]
        [InlineData("['9']")]
        [InlineData("[\"9\"]")]
        [InlineData("[null]")]
        [InlineData("[1,null]")]
        [InlineData("[true]")]
        [InlineData("[[1]]")]
        [InlineData("[9 9]")]
        [InlineData("[9] // c")]
        [InlineData("[9 /* c */]")]
        [InlineData("[1,2")]
        [InlineData("1,2]")]
        [InlineData("[1;2]")]
        [InlineData("null")]
        [InlineData("1")]
        [InlineData("\"[1]\"")]
        [InlineData("{\"a\":1}")]
        public void ValidateInput_IntArray_Rejected(string value)
        {
            AssertInputFails(OneParam("int[]"), value);
        }

        [Theory]
        [InlineData("[\u00A0 1]")]
        [InlineData("\u00A0[1]")]
        [InlineData("\uFEFF[1]")]
        public void ValidateInput_NonJsonWhitespace_Fails(string value)
        {
            AssertInputFails(OneParam("int[]"), value);
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("[\"\"]")]
        [InlineData("[\"a\",\"b\"]")]
        [InlineData("[\"\uD83D\uDE00\",\"2024-01-01\"]")]
        public void ValidateInput_StringArray_Accepted(string value)
        {
            AssertInputOk(OneParam("string[]"), value);
        }

        [Theory]
        [InlineData("[1]")]
        [InlineData("[\"a\",1]")]
        [InlineData("[\"a\",null]")]
        [InlineData("[null]")]
        [InlineData("[\"a\",]")]
        [InlineData("['a']")]
        [InlineData("[[\"a\"]]")]
        [InlineData("[\"\\uD800\"]")]
        [InlineData("\"a\"")]
        [InlineData("null")]
        public void ValidateInput_StringArray_Rejected(string value)
        {
            AssertInputFails(OneParam("string[]"), value);
        }

        // ================= nesting depth =================

        [Fact]
        public void ValidateInput_NestingDeeperThan8_FailsWithDepthMessage()
        {
            var deep = new string('[', 9) + "1" + new string(']', 9);

            var error = AssertInputFails(OneParam("int[]"), deep);

            Assert.Contains("lồng", error.Message);
        }

        [Fact]
        public void ValidateInput_NestingOf7ContainersWithScalar_IsNotADepthError_ButStillWrongType()
        {
            var deep = new string((char)91, 7) + "1" + new string((char)93, 7); // scalar leaf counts as level 8

            var error = AssertInputFails(OneParam("int[]"), deep);

            Assert.DoesNotContain("lồng", error.Message);
        }

        [Fact]
        public void ValidateExpectedOutput_NestingDeeperThan8_Fails()
        {
            AssertOutputFails(Returning("int[]"), new string('[', 9) + new string(']', 9));
        }

        // ================= multi-type signature + message format =================

        [Fact]
        public void ValidateInput_MultiType_AllValid_Ok()
        {
            var input = "9223372036854775807\n1e308\ntrue\n\"hello\"\n[\"a\",\"b\"]";
            AssertInputOk(MultiType(), input);
        }

        [Fact]
        public void ValidateInput_MultiType_CrlfWithTrailingBlank_Ok()
        {
            var input = "-9223372036854775808\r\n3\r\nfalse\r\n\"\"\r\n[]\r\n\r\n";
            AssertInputOk(MultiType(), input);
        }

        [Theory]
        [InlineData("x\n1.5\ntrue\n\"s\"\n[]", 1, "a")]
        [InlineData("1\n1e400\ntrue\n\"s\"\n[]", 2, "b")]
        [InlineData("1\n1.5\n1\n\"s\"\n[]", 3, "flag")]
        [InlineData("1\n1.5\nTrue\n\"s\"\n[]", 3, "flag")]
        [InlineData("1\n1.5\ntrue\n9\n[]", 4, "s")]
        [InlineData("1\n1.5\ntrue\n\"s\"\n[1]", 5, "arr")]
        [InlineData("1\n1.5\ntrue\n\"s\"\n[null]", 5, "arr")]
        [InlineData("1\n1.5\ntrue\n\"s\"\nnull", 5, "arr")]
        public void ValidateInput_MultiType_BadLine_MessageNamesLineAndParameter(string input, int line, string name)
        {
            var error = AssertInputFails(MultiType(), input);

            Assert.StartsWith("Dòng " + line + " (tham số '" + name + "'): ", error.Message);
        }

        [Fact]
        public void ValidateInput_MultiType_LongOverflow_Fails()
        {
            AssertInputFails(MultiType(), "9223372036854775808\n1\ntrue\n\"s\"\n[]");
        }

        [Fact]
        public void ValidateInput_FirstBadLineIsReported()
        {
            var error = AssertInputFails(MultiType(), "x\nx\nx\nx\nx");

            Assert.StartsWith("Dòng 1 (", error.Message);
        }

        [Fact]
        public void ValidateInput_ErrorIsValidationKind_WithStableCode()
        {
            var error = AssertInputFails(TwoSum(), "");

            Assert.Equal("TestCase.InvalidInput", error.Code);
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
        }

        // ================= ValidateExpectedOutput =================

        [Theory]
        [InlineData("[0,1]")]
        [InlineData("[0,1]\n")]
        [InlineData("[0,1]  \r\n\r\n")]
        [InlineData("[0,1]\t\n  \n")]
        [InlineData("[]")]
        [InlineData("[0,1]\r\n")]
        public void ValidateExpectedOutput_IntArray_Accepted(string output)
        {
            AssertOutputOk(TwoSum(), output);
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("\n")]
        [InlineData("\r\n\r\n")]
        [InlineData(null)]
        [InlineData(" [0,1]")]
        [InlineData("\n[0,1]")]
        [InlineData("\t[0,1]")]
        [InlineData("\r\n[0,1]")]
        [InlineData("[0,1] x")]
        [InlineData("[0,1]\n[2,3]")]
        [InlineData("[0,1]\n2")]
        [InlineData("[0,1] [2,3]")]
        [InlineData("[1.5]")]
        [InlineData("[null]")]
        [InlineData("null")]
        [InlineData("{\"a\":1}")]
        [InlineData("1")]
        [InlineData("\"[0,1]\"")]
        [InlineData("[0,1,]")]
        [InlineData("[0,\n1]")]
        [InlineData("[0,\r\n1]")]
        [InlineData("[0, 1]")]
        [InlineData("[0,\t1]")]
        [InlineData("[ 0,1]")]
        [InlineData("[0,1 ]")]
        [InlineData("[\"x\\\\\", \"y\"]")]
        [InlineData("[0,1")]
        [InlineData("\u00A0[0,1]")]
        [InlineData("[0,1]\u00A0")]
        public void ValidateExpectedOutput_IntArray_Rejected(string output)
        {
            AssertOutputFails(TwoSum(), output);
        }

        [Theory]
        [InlineData("1e3")]
        [InlineData("1.0")]
        [InlineData("2147483648")]
        [InlineData("\"1\"")]
        [InlineData("null")]
        [InlineData("true")]
        [InlineData("[1]")]
        public void ValidateExpectedOutput_Int_Rejected(string output)
        {
            AssertOutputFails(Returning("int"), output);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-2147483648")]
        [InlineData("2147483647\n")]
        public void ValidateExpectedOutput_Int_Accepted(string output)
        {
            AssertOutputOk(Returning("int"), output);
        }

        [Theory]
        [InlineData("long", "9223372036854775807", true)]
        [InlineData("long", "9223372036854775808", false)]
        [InlineData("long", "-9223372036854775809", false)]
        [InlineData("double", "1e308", true)]
        [InlineData("double", "1e400", false)]
        [InlineData("double", "7", true)]
        [InlineData("bool", "true", true)]
        [InlineData("bool", "True", false)]
        [InlineData("bool", "1", false)]
        [InlineData("string", "\"\"", true)]
        [InlineData("string", "\"abc\"\n", true)]
        [InlineData("string", "abc", false)]
        [InlineData("string", "\"a\"\n\"b\"", false)]
        [InlineData("string[]", "[\"a\",\"b\"]", true)]
        [InlineData("string[]", "[\"a\",1]", false)]
        [InlineData("string[]", "[null]", false)]
        public void ValidateExpectedOutput_EachReturnType(string type, string output, bool ok)
        {
            var sig = Returning(type);
            if (ok) AssertOutputOk(sig, output);
            else AssertOutputFails(sig, output);
        }

        [Fact]
        public void ValidateExpectedOutput_ErrorMessage_MentionsReturnType()
        {
            var r = _validator.ValidateExpectedOutput(Returning("int"), "1.5");

            Assert.True(r.IsFailure);
            Assert.StartsWith("Kết quả mong đợi", r.Error.Message);
            Assert.Contains("int", r.Error.Message);
        }

        [Theory]
        [InlineData("[\"a b\",\"c\\\" d\"]")]
        [InlineData("[\"a b\",\"c\\\" d\"]\n")]
        [InlineData("[\"x\\\\\",\"y\"]")]
        [InlineData("[\" \",\"\\t\"]")]
        public void ValidateExpectedOutput_StringArray_WhitespaceInsideStringsIsOk(string output)
        {
            AssertOutputOk(Returning("string[]"), output);
        }

        [Theory]
        [InlineData("[\"x\\\\\", \"y\"]")]
        [InlineData("[\"a\",\t\"b\"]")]
        [InlineData("[\"a\"\n,\"b\"]")]
        public void ValidateExpectedOutput_StringArray_WhitespaceOutsideStringsFails(string output)
        {
            AssertOutputFails(Returning("string[]"), output);
        }

        [Fact]
        public void ValidateExpectedOutput_TextOfExactlyMaxLength_Ok()
        {
            var sig = Returning("string");
            var text = "\"" + new string('a', TestCaseFormatValidator.MaxTextLength - 2) + "\"";
            Assert.Equal(1000000, text.Length);
            AssertOutputOk(sig, text);
        }

        [Fact]
        public void ValidateExpectedOutput_TextOfMaxLengthPlusOne_Fails()
        {
            var text = "\"" + new string('a', TestCaseFormatValidator.MaxTextLength - 1) + "\"";
            Assert.Equal(1000001, text.Length);
            AssertOutputFails(Returning("string"), text);
        }

        [Fact]
        public void ValidateInput_TextOfExactlyMaxLength_Ok()
        {
            var text = "\"" + new string('a', TestCaseFormatValidator.MaxTextLength - 2) + "\"";
            AssertInputOk(OneParam("string"), text);
        }

        [Fact]
        public void ValidateInput_TextOfMaxLengthPlusOne_Fails()
        {
            var text = "\"" + new string('a', TestCaseFormatValidator.MaxTextLength - 1) + "\"";
            Assert.Equal(1000001, text.Length);
            AssertInputFails(OneParam("string"), text);
        }

        [Fact]
        public void ValidateInput_OverLengthIsRejectedEvenIfOnlyTrailingBlank()
        {
            // length is checked before parsing/trimming
            var text = "1" + new string('\n', TestCaseFormatValidator.MaxTextLength);
            AssertInputFails(OneParam("int"), text);
        }

        [Fact]
        public void MaxTextLength_IsOneMillion()
        {
            Assert.Equal(1000000, TestCaseFormatValidator.MaxTextLength);
        }

        // ================= misc =================

        [Fact]
        public void Validator_DoesNotModifyInput_AndIsRepeatable()
        {
            var sig = TwoSum();
            var input = "[2,7]  \r\n9\r\n\r\n";

            var first = _validator.ValidateInput(sig, input);
            var second = _validator.ValidateInput(sig, input);

            Assert.True(first.IsSuccess);
            Assert.True(second.IsSuccess);
            Assert.Equal("[2,7]  \r\n9\r\n\r\n", input);
        }

        [Fact]
        public void Validator_SameInstanceUsedConcurrently_GivesStableResults()
        {
            var sig = MultiType();
            var good = "1\n1.5\ntrue\n\"s\"\n[\"a\"]";
            var bad = "1\n1.5\n1\n\"s\"\n[\"a\"]";
            var outcomes = new ConcurrentBag<string>();

            Parallel.For(0, 400, i =>
            {
                var a = _validator.ValidateInput(sig, good);
                var b = _validator.ValidateInput(sig, bad);
                var c = _validator.ValidateExpectedOutput(TwoSum(), "[0,1]");
                outcomes.Add(a.IsSuccess + "|" + (b.IsFailure ? b.Error.Message.Substring(0, 6) : "OK") + "|" + c.IsSuccess);
            });

            Assert.Equal(400, outcomes.Count);
            Assert.All(outcomes, o => Assert.Equal("True|Dòng 3|True", o));
        }

        [Fact]
        public void AddApplication_RegistersParserAndValidatorAsSingletons()
        {
            var services = new ServiceCollection();
            services.AddApplication();

            using (var provider = services.BuildServiceProvider())
            {
                var parser1 = provider.GetRequiredService<FunctionSignatureParser>();
                var parser2 = provider.GetRequiredService<FunctionSignatureParser>();
                var validator1 = provider.GetRequiredService<TestCaseFormatValidator>();
                var validator2 = provider.GetRequiredService<TestCaseFormatValidator>();

                Assert.Same(parser1, parser2);
                Assert.Same(validator1, validator2);

                using (var scope = provider.CreateScope())
                {
                    Assert.Same(parser1, scope.ServiceProvider.GetRequiredService<FunctionSignatureParser>());
                    Assert.Same(validator1, scope.ServiceProvider.GetRequiredService<TestCaseFormatValidator>());
                }
            }
        }
    }
}
