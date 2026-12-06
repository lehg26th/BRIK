using System;
using System.Linq;
using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Problems.Templates;
using BRIK.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Application.Judging
{
    public class JudgeProgramBuilderTests
    {
        internal const string TwoSumJson =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private const string HalfJson =
            "{\"name\":\"half\",\"params\":[{\"name\":\"x\",\"type\":\"double\"}],\"returns\":\"double\"}";

        private static JudgeProgramBuilder NewBuilder()
        {
            return new JudgeProgramBuilder(
                new FunctionSignatureParser(),
                new IJudgeDriverStrategy[]
                {
                    new PythonJudgeDriverStrategy(),
                    new CSharpJudgeDriverStrategy(),
                    new CppJudgeDriverStrategy()
                });
        }

        [Fact]
        public void Build_UnsupportedLanguage_FailsWithLanguageNotSupported()
        {
            var r = NewBuilder().Build(TwoSumJson, "x", (Language)99);
            Assert.True(r.IsFailure);
            Assert.Equal("Judge.LanguageNotSupported", r.Error.Code);
            Assert.Equal(JudgingErrorCodes.LanguageNotSupported, r.Error.Code);
        }

        [Fact]
        public void Build_LanguageWithoutStrategy_Fails()
        {
            var builder = new JudgeProgramBuilder(new FunctionSignatureParser(), new IJudgeDriverStrategy[] { new PythonJudgeDriverStrategy() });
            var r = builder.Build(TwoSumJson, "x", Language.CSharp);
            Assert.Equal(JudgingErrorCodes.LanguageNotSupported, r.Error.Code);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("")]
        [InlineData("{\"name\":\"solution\",\"params\":[{\"name\":\"a\",\"type\":\"int\"}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"}")]
        public void Build_InvalidSignatureJson_FailsWithSignatureInvalid(string json)
        {
            var r = NewBuilder().Build(json, "code", Language.Python);
            Assert.True(r.IsFailure);
            Assert.Equal(SignatureErrorCodes.SignatureInvalid, r.Error.Code);
            Assert.Equal("Signature.Invalid", r.Error.Code);
        }

        [Fact]
        public void Build_NullUserCode_Throws()
        {
            var b = NewBuilder();
            Assert.Throws<ArgumentNullException>(() => b.Build(TwoSumJson, null, Language.Python));
            var sig = new FunctionSignatureParser().Parse(TwoSumJson).Value;
            Assert.Throws<ArgumentNullException>(() => b.Build(sig, null, Language.CSharp));
        }

        [Fact]
        public void Build_NullSignature_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => NewBuilder().Build((FunctionSignature)null, "x", Language.Python));
        }

        [Fact]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new JudgeProgramBuilder(null, new IJudgeDriverStrategy[0]));
            Assert.Throws<ArgumentNullException>(() => new JudgeProgramBuilder(new FunctionSignatureParser(), null));
        }

        [Fact]
        public void Constructor_TwoStrategiesForSameLanguage_Throws()
        {
            Assert.Throws<ArgumentException>(() => new JudgeProgramBuilder(
                new FunctionSignatureParser(),
                new IJudgeDriverStrategy[] { new PythonJudgeDriverStrategy(), new PythonJudgeDriverStrategy() }));
        }

        [Theory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public void Build_StripsLeadingBom_KeepsUserCodeVerbatim(Language language)
        {
            const string user = "class Solution:\n    def twoSum(self, nums, target):\r\n        return [0, 1]  # é \"q\" \\ '";
            var r = NewBuilder().Build(TwoSumJson, ((char)0xFEFF).ToString() + user, language);

            Assert.True(r.IsSuccess);
            Assert.False(r.Value.IndexOf((char)0xFEFF) >= 0); // char overload = ordinal; the string overload is culture-sensitive and ignores BOM
            Assert.Contains(user, r.Value);
        }

        [Fact]
        public void Build_Python_FirstLineIsPrefix_UserCodeFollows()
        {
            var r = NewBuilder().Build(TwoSumJson, "class Solution:\n    pass", Language.Python);

            Assert.True(r.IsSuccess);
            var lines = r.Value.Split('\n');
            Assert.Equal(PythonJudgeDriverStrategy.Prefix, lines[0]);
            Assert.Equal("class Solution:", lines[1]);
            Assert.Contains("Solution().twoSum(", r.Value);
        }

        [Fact]
        public void Build_Python_DoubleParameter_IsConvertedToFloat()
        {
            var withDouble = NewBuilder().Build(HalfJson, "x", Language.Python).Value;
            var withoutDouble = NewBuilder().Build(TwoSumJson, "x", Language.Python).Value;

            Assert.Contains("float(", withDouble);
            Assert.DoesNotContain("float(", withoutDouble);
        }

        [Fact]
        public void Build_CSharp_HasLineDirectivesAndEntryCall()
        {
            var r = NewBuilder().Build(TwoSumJson, "public class Solution { }", Language.CSharp);

            Assert.True(r.IsSuccess);
            Assert.Contains("#line 1\npublic class Solution { }", r.Value);
            Assert.Contains("#line default", r.Value);
            Assert.Contains("new global::Solution().TwoSum(", r.Value);
            Assert.Contains("class " + CSharpJudgeDriverStrategy.DriverClassName, r.Value);
            Assert.StartsWith(CSharpJudgeDriverStrategy.Prefix, r.Value);
        }

        [Fact]
        public void Build_Cpp_HasPrefixLineDirectivesAndEntryCall()
        {
            var r = NewBuilder().Build(TwoSumJson, "class Solution { };", Language.Cpp);

            Assert.True(r.IsSuccess);
            Assert.StartsWith(CppJudgeDriverStrategy.Prefix, r.Value);
            Assert.Contains("#line 1\nclass Solution { };", r.Value);
            Assert.Contains("Solution().twoSum(", r.Value);
        }

        [Fact]
        public void Build_SameInputTwice_IsDeterministic()
        {
            var b = NewBuilder();
            Assert.Equal(b.Build(TwoSumJson, "c", Language.CSharp).Value, b.Build(TwoSumJson, "c", Language.CSharp).Value);
            Assert.Equal(b.Build(TwoSumJson, "c", Language.Cpp).Value, b.Build(TwoSumJson, "c", Language.Cpp).Value);
        }

        [Fact]
        public void AddJudgePrograms_RegistersBuilderForPythonCSharpAndCpp()
        {
            var services = new ServiceCollection();
            services.AddJudgePrograms();
            var builder = services.BuildServiceProvider().GetRequiredService<IJudgeProgramBuilder>();

            Assert.True(builder.Build(TwoSumJson, "x", Language.Python).IsSuccess);
            Assert.True(builder.Build(TwoSumJson, "x", Language.CSharp).IsSuccess);
            Assert.True(builder.Build(TwoSumJson, "x", Language.Cpp).IsSuccess);
            Assert.Equal(JudgingErrorCodes.LanguageNotSupported, builder.Build(TwoSumJson, "x", (Language)99).Error.Code);
        }

        // ---- the driver's method name must be the one the starter code (T16) generates ----
        [Theory]
        [InlineData("twoSum")]
        [InlineData("isPalindrome")]
        [InlineData("solve")]
        [InlineData("a")]
        [InlineData("maxProfit")]
        [InlineData("lengthOfLongestSubstring")]
        public void CSharpMethodName_MatchesStarterCodeTemplate(string functionName)
        {
            var json = "{\"name\":\"" + functionName + "\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";
            var sig = new FunctionSignatureParser().Parse(json).Value;
            var services = new ServiceCollection();
            services.AddCodeTemplates();
            var template = services.BuildServiceProvider().GetRequiredService<ICodeTemplateGenerator>()
                .Generate(sig, Language.CSharp).Value;

            Assert.Contains(" " + CSharpJudgeDriverStrategy.CSharpMethodName(sig.Name) + "(", template);
        }

        [Theory]
        [InlineData("twoSum")]
        [InlineData("isPalindrome")]
        [InlineData("solve")]
        [InlineData("a")]
        [InlineData("maxProfit")]
        [InlineData("lengthOfLongestSubstring")]
        public void CppMethodName_MatchesStarterCodeTemplate(string functionName)
        {
            var json = "{\"name\":\"" + functionName + "\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";
            var sig = new FunctionSignatureParser().Parse(json).Value;
            var services = new ServiceCollection();
            services.AddCodeTemplates();
            var provider = services.BuildServiceProvider();
            var template = provider.GetRequiredService<ICodeTemplateGenerator>().Generate(sig, Language.Cpp).Value;
            var program = new JudgeProgramBuilder(new FunctionSignatureParser(), new[] { new CppJudgeDriverStrategy() })
                .Build(sig, template, Language.Cpp).Value;

            Assert.Contains(" " + sig.Name + "(", template);
            Assert.Contains("Solution()." + sig.Name + "(", program);
        }
    }

    public class SignatureReservedNameTests
    {
        private static bool FunctionNameAccepted(string name)
        {
            var json = "{\"name\":\"" + name + "\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";
            return new FunctionSignatureParser().Parse(json).IsSuccess;
        }

        private static bool ParameterNameAccepted(string name)
        {
            var json = "{\"name\":\"fn\",\"params\":[{\"name\":\"" + name + "\",\"type\":\"int\"}],\"returns\":\"int\"}";
            return new FunctionSignatureParser().Parse(json).IsSuccess;
        }

        [Theory]
        [InlineData("solution")]
        [InlineData("Solution")]
        [InlineData("SOLUTION")]
        [InlineData("SoLuTiOn")]
        [InlineData("program")]
        [InlineData("main")]
        [InlineData("toString")]
        [InlineData("getType")]
        [InlineData("getHashCode")]
        [InlineData("equals")]
        [InlineData("finalize")]
        [InlineData("memberwiseClone")]
        [InlineData("referenceEquals")]
        public void ReservedName_IsRejected_AsFunctionAndAsParameter(string name)
        {
            Assert.False(FunctionNameAccepted(name), "function name " + name);
            Assert.False(ParameterNameAccepted(name), "parameter name " + name);
        }

        [Theory]
        [InlineData("twoSum")]
        [InlineData("solve")]
        [InlineData("solutions")]
        [InlineData("mainValue")]
        [InlineData("programs")]
        [InlineData("toStringx")]
        public void OrdinaryName_IsAccepted_AsFunctionAndAsParameter(string name)
        {
            Assert.True(FunctionNameAccepted(name), "function name " + name);
            Assert.True(ParameterNameAccepted(name), "parameter name " + name);
        }
    }
}
