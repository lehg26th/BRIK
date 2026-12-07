using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Problems.Templates;
using BRIK.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Application.Problems
{
    public class CodeTemplateGeneratorTests
    {
        private const string TwoSumSignatureJson =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private static ICodeTemplateGenerator CreateGenerator()
        {
            var services = new ServiceCollection();
            services.AddCodeTemplates();
            var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            return provider.GetRequiredService<ICodeTemplateGenerator>();
        }

        [Fact]
        public void Generate_TwoSum_CSharp_ProducesExpectedStarterCode()
        {
            var generator = CreateGenerator();

            var result = generator.Generate(TwoSumSignatureJson, Language.CSharp);

            Assert.True(result.IsSuccess);
            var expected = string.Join("\n", new[]
            {
                "public class Solution {",
                "    public int[] TwoSum(int[] nums, int target) {",
                "        // TODO: Viết lời giải của bạn ở đây",
                "    }",
                "}"
            });
            Assert.Equal(expected, result.Value);
        }

        [Fact]
        public void Generate_TwoSum_Python_ProducesExpectedStarterCode()
        {
            var generator = CreateGenerator();

            var result = generator.Generate(TwoSumSignatureJson, Language.Python);

            Assert.True(result.IsSuccess);
            var expected = string.Join("\n", new[]
            {
                "class Solution:",
                "    def twoSum(self, nums: List[int], target: int) -> List[int]:",
                "        # TODO: Viết lời giải của bạn ở đây",
                "        pass"
            });
            Assert.Equal(expected, result.Value);
        }

        [Fact]
        public void Generate_TwoSum_Cpp_ProducesExpectedStarterCode()
        {
            var generator = CreateGenerator();

            var result = generator.Generate(TwoSumSignatureJson, Language.Cpp);

            Assert.True(result.IsSuccess);
            var expected = string.Join("\n", new[]
            {
                "class Solution {",
                "public:",
                "    vector<int> twoSum(vector<int>& nums, int target) {",
                "        // TODO: Viết lời giải của bạn ở đây",
                "    }",
                "};"
            });
            Assert.Equal(expected, result.Value);
        }

        [Theory]
        [InlineData("int", "int", "int", "int")]
        [InlineData("long", "long", "int", "long long")]
        [InlineData("double", "double", "float", "double")]
        [InlineData("bool", "bool", "bool", "bool")]
        [InlineData("string", "string", "str", "string")]
        [InlineData("int[]", "int[]", "List[int]", "vector<int>&")]
        [InlineData("string[]", "string[]", "List[str]", "vector<string>&")]
        public void Generate_AllSupportedTypes_MapCorrectlyAcrossThreeLanguages(
            string br24Type, string expectedCSharp, string expectedPython, string expectedCppParam)
        {
            var generator = CreateGenerator();
            var json = "{\"name\":\"solve\",\"params\":[{\"name\":\"x\",\"type\":\"" + br24Type + "\"}],\"returns\":\"" + br24Type + "\"}";

            var cs = generator.Generate(json, Language.CSharp);
            var py = generator.Generate(json, Language.Python);
            var cpp = generator.Generate(json, Language.Cpp);

            Assert.True(cs.IsSuccess);
            Assert.Contains("public " + expectedCSharp + " Solve(" + expectedCSharp + " x)", cs.Value);

            Assert.True(py.IsSuccess);
            Assert.Contains("def solve(self, x: " + expectedPython + ") -> " + expectedPython + ":", py.Value);

            Assert.True(cpp.IsSuccess);
            Assert.Contains("solve(" + expectedCppParam + " x)", cpp.Value);
        }

        [Fact]
        public void Generate_InvalidSignatureJson_ReturnsValidationFailure()
        {
            var generator = CreateGenerator();

            var result = generator.Generate("{not-valid-json}", Language.CSharp);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(SignatureErrorCodes.SignatureInvalid, result.Error.Code);
        }

        [Fact]
        public void Generate_UnsupportedLanguage_ReturnsValidationFailure()
        {
            var generator = CreateGenerator();

            var result = generator.Generate(TwoSumSignatureJson, (Language)99);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal("Language.Unsupported", result.Error.Code);
        }
    }
}
