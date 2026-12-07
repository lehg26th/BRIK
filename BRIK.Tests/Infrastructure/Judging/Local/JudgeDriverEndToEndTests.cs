using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Problems.Templates;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Infrastructure.Judging;
using BRIK.Tests.Application.Judging;
using BRIK.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Local
{
    /// <summary>Theory that skips (not fails) when python, g++, csc or the slots are missing.</summary>
    public sealed class DriverTheoryAttribute : TheoryAttribute
    {
        public DriverTheoryAttribute()
        {
            foreach (var p in new[]
            {
                @"C:\brik-judge\python\python.exe",
                @"C:\brik-judge\mingw\bin\g++.exe",
                @"C:\brik-judge\roslyn\csc.exe",
                @"C:\brik-judge\slots\0"
            })
            {
                if (!File.Exists(p) && !Directory.Exists(p))
                {
                    Skip = p + " not found: run setup-local-judge.ps1 to enable Judge tests.";
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Starter code (T16) + solution + JudgeProgramBuilder (T23) + LocalProcessCodeRunner (T20, DEMO MODE),
    /// compared with OutputComparer. One class = tests run one after another, so slots are never contended.
    /// </summary>
    [Trait("Category", "Judge")]
    [Collection("JudgeSlots")]
    public sealed class JudgeDriverEndToEndTests
    {
        private const string TwoSum =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private readonly ICodeRunner _runner;
        private readonly IJudgeProgramBuilder _builder;
        private readonly ICodeTemplateGenerator _templates;
        private readonly SandboxLimits _limits = new SandboxLimits(5000, 256, 1024 * 1024);

        public JudgeDriverEndToEndTests()
        {
            var services = new ServiceCollection();
            services.AddCodeTemplates();
            services.AddJudgePrograms();
            JudgingServiceCollectionExtensions.AddJudging(services, new JudgeOptions(@"C:\brik-judge", 2, 20000, 200), null);
            var provider = services.BuildServiceProvider();
            _runner = provider.GetRequiredService<ICodeRunner>();
            _builder = provider.GetRequiredService<IJudgeProgramBuilder>();
            _templates = provider.GetRequiredService<ICodeTemplateGenerator>();
        }

        private sealed class Outcome
        {
            public CompileResult Compile;
            public RunResult Run;
        }

        private static string Sig(string name, string paramsJson, string returns)
        {
            return "{\"name\":\"" + name + "\",\"params\":[" + paramsJson + "],\"returns\":\"" + returns + "\"}";
        }

        private static string P(string name, string type)
        {
            return "{\"name\":\"" + name + "\",\"type\":\"" + type + "\"}";
        }

        /// <summary>Puts <paramref name="body"/> into the empty function of the T16 starter code.</summary>
        private string Solution(string sigJson, Language language, string body)
        {
            var template = _templates.Generate(sigJson, language).Value;
            var indented = string.Join("\n", body.Split('\n').Select(l => "        " + l));
            if (language == Language.Python)
            {
                Assert.Contains("        pass", template);
                return template.Replace("        pass", indented);
            }

            const string placeholder = "        // TODO: Viết lời giải của bạn ở đây\n    }";
            Assert.Contains(placeholder, template);
            var at = template.IndexOf(placeholder, StringComparison.Ordinal);
            return template.Substring(0, at) + indented + "\n    }" + template.Substring(at + placeholder.Length);
        }

        private async Task<Outcome> ExecuteAsync(string sigJson, Language language, string userCode, string stdin)
        {
            var program = _builder.Build(sigJson, userCode, language);
            Assert.True(program.IsSuccess);

            using (var session = await _runner.StartAsync(language, program.Value, _limits, CancellationToken.None))
            {
                var outcome = new Outcome { Compile = await session.CompileAsync(CancellationToken.None) };
                if (outcome.Compile.Success) outcome.Run = await session.RunAsync(stdin, CancellationToken.None);
                return outcome;
            }
        }

        private Task<Outcome> JudgeAsync(string sigJson, Language language, string pyBody, string csBody, string cppBody, string stdin)
        {
            string body;
            switch (language)
            {
                case Language.Python: body = pyBody; break;
                case Language.CSharp: body = csBody; break;
                case Language.Cpp: body = cppBody; break;
                default: throw new ArgumentOutOfRangeException("language", language, null);
            }
            return ExecuteAsync(sigJson, language, Solution(sigJson, language, body), stdin);
        }

        private static SignatureType ReturnType(string sigJson)
        {
            return new FunctionSignatureParser().Parse(sigJson).Value.ReturnType;
        }

        private async Task AssertAcceptedAsync(string sigJson, Language language, string pyBody, string csBody, string cppBody, string stdin, string expected)
        {
            var o = await JudgeAsync(sigJson, language, pyBody, csBody, cppBody, stdin);
            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.False(o.Run.TimedOut);
            Assert.Equal(0, o.Run.ExitCode);
            Assert.True(OutputComparer.Matches(o.Run.Stdout, expected, ReturnType(sigJson)),
                "stdout was: [" + o.Run.Stdout + "] expected: [" + expected + "]");
        }

        private const string TwoSumPy =
            "for i in range(len(nums)):\n    for j in range(i + 1, len(nums)):\n        if nums[i] + nums[j] == target:\n            return [i, j]\nreturn []";

        private const string TwoSumCs =
            "for (int i = 0; i < nums.Length; i++)\n    for (int j = i + 1; j < nums.Length; j++)\n        if (nums[i] + nums[j] == target) return new int[] { i, j };\nreturn new int[0];";

        private const string TwoSumCpp =
            "for (int i = 0; i < (int)nums.size(); i++)\n    for (int j = i + 1; j < (int)nums.size(); j++)\n        if (nums[i] + nums[j] == target) return { i, j };\nreturn {};";

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task TwoSum_Accepted(Language language)
        {
            return AssertAcceptedAsync(TwoSum, language, TwoSumPy, TwoSumCs, TwoSumCpp, "[2,7,11,15]\n9", "[0,1]");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public async Task TwoSum_StdoutIsExactlyOneCompactJsonLine(Language language)
        {
            var o = await JudgeAsync(TwoSum, language, TwoSumPy, TwoSumCs, TwoSumCpp, "[2,7,11,15]\n9");
            Assert.Equal("[0,1]", OutputComparer.Normalize(o.Run.Stdout));
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task TwoSum_CrlfTrailingSpacesAndBlankLines_Accepted(Language language)
        {
            return AssertAcceptedAsync(TwoSum, language, TwoSumPy, TwoSumCs, TwoSumCpp, "[2,7,11,15]  \r\n9\t\r\n\r\n \r\n", "[0,1]");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public async Task Vietnamese_AndEmoji_WithDebugPrints_StdoutOnlyHasResult(Language language)
        {
            var sig = Sig("echo", P("s", "string"), "string");
            var text = "Xin ch\u00e0o \u0110\u1eb7ng \U0001F600";
            var o = await JudgeAsync(sig, language,
                "print('debug', s)\nreturn s",
                "System.Console.WriteLine(\"debug \" + s);\nSystem.Console.Out.Write(\"more debug\");\nreturn s;",
                "cout << \"debug \" << s << endl;\nprintf(\"more debug\");\nreturn s;",
                "\"" + text + "\"\n");

            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.Equal(0, o.Run.ExitCode);
            Assert.Equal("\"" + text + "\"", OutputComparer.Normalize(o.Run.Stdout));
            Assert.True(OutputComparer.Matches(o.Run.Stdout, "\"" + text + "\"", SignatureType.String));
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public async Task EscapedString_IsPrintedIdentically(Language language)
        {
            var sig = Sig("echo", P("s", "string"), "string");
            const string json = "\"a\\\"b\\\\c\\nd\\te\\u0001f\"";

            var o = await JudgeAsync(sig, language, "return s", "return s;", "return s;", json + "\n");

            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.Equal(json, OutputComparer.Normalize(o.Run.Stdout));
            Assert.True(OutputComparer.Matches(o.Run.Stdout, json, SignatureType.String));
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task Double_OneThird_MatchesWithinTolerance(Language language)
        {
            var sig = Sig("third", P("x", "double"), "double");
            return AssertAcceptedAsync(sig, language, "return x / 3", "return x / 3;", "return x / 3.0;", "1", "0.333333");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task Double_PointOnePlusPointTwo_MatchesPointThree(Language language)
        {
            var sig = Sig("plus", P("a", "double") + "," + P("b", "double"), "double");
            return AssertAcceptedAsync(sig, language, "return a + b", "return a + b;", "return a + b;", "0.1\n0.2", "0.3");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task Double_IntegerInput_IsAcceptedForDoubleParameter(Language language)
        {
            var sig = Sig("third", P("x", "double"), "double");
            return AssertAcceptedAsync(sig, language, "return x * 2", "return x * 2;", "return x * 2;", "3", "6.0");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task Long_MinValue_RoundTrips(Language language)
        {
            var sig = Sig("same", P("x", "long"), "long");
            return AssertAcceptedAsync(sig, language, "return x", "return x;", "return x;", "-9223372036854775808", "-9223372036854775808");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task Bool_IsPrintedLowercase(Language language)
        {
            var sig = Sig("flip", P("b", "bool"), "bool");
            return AssertAcceptedAsync(sig, language, "return not b", "return !b;", "return !b;", "true", "false");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task StringArray_Reversed(Language language)
        {
            var sig = Sig("rev", P("a", "string[]"), "string[]");
            return AssertAcceptedAsync(sig, language, "return a[::-1]", "System.Array.Reverse(a);\nreturn a;",
                "std::reverse(a.begin(), a.end());\nreturn a;",
                "[\"a\", \"b\", \"c\"]", "[\"c\",\"b\",\"a\"]");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public Task EmptyIntArray_RoundTrips(Language language)
        {
            var sig = Sig("same", P("a", "int[]"), "int[]");
            return AssertAcceptedAsync(sig, language, "return a", "return a;", "return a;", "[]", "[]");
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public async Task UserException_ExitsNonZero_WithEmptyStdout(Language language)
        {
            var sig = Sig("boom", P("x", "int"), "int");
            var o = await JudgeAsync(sig, language,
                "raise ValueError('boom')",
                "throw new System.InvalidOperationException(\"boom\");",
                "throw std::runtime_error(\"boom\");",
                "1");

            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.False(o.Run.TimedOut);
            Assert.NotEqual(0, o.Run.ExitCode);
            Assert.Equal(string.Empty, o.Run.Stdout.Trim());
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public async Task WrongNumberOfInputLines_ExitsNonZero(Language language)
        {
            var sig = Sig("plus", P("a", "int") + "," + P("b", "int"), "int");
            var o = await JudgeAsync(sig, language, "return a + b", "return a + b;", "return a + b;", "1");

            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.NotEqual(0, o.Run.ExitCode);
            Assert.Equal(string.Empty, o.Run.Stdout.Trim());
        }

        // Python's driver does not type-check input (json.loads then pass-through): BR-25 guarantees the
        // shape at authoring time (TestCaseFormatValidator), so only C# and C++ drivers are strict here.
        [DriverTheory]
        [InlineData(Language.CSharp)]
        [InlineData(Language.Cpp)]
        public async Task InputOfWrongType_ExitsNonZero(Language language)
        {
            var sig = Sig("same", P("x", "int"), "int");
            var o = await JudgeAsync(sig, language, "return x", "return x;", "return x;", "\"text\"");

            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.NotEqual(0, o.Run.ExitCode);
        }

        [DriverTheory]
        [InlineData(Language.CSharp)]
        public async Task CSharp_SyntaxError_IsCompileError_WithUserLineNumber(Language language)
        {
            var sig = Sig("same", P("x", "int"), "int");
            // Line 3 of the user's code is the broken one.
            const string code = "public class Solution {\n    public int Same(int x) {\n        return x +;\n    }\n}";

            var o = await ExecuteAsync(sig, language, code, "1");

            Assert.False(o.Compile.Success);
            Assert.Contains("error CS", o.Compile.Message);
            Assert.Contains("main.cs(3,", o.Compile.Message);
            Assert.DoesNotContain("brik-judge", o.Compile.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(o.Run);
        }

        [DriverTheory]
        [InlineData(Language.Cpp)]
        public async Task Cpp_SyntaxError_IsCompileError_WithUserLineNumber(Language language)
        {
            var sig = Sig("same", P("x", "int"), "int");
            // Line 4 of the user's code is the broken one.
            const string code = "class Solution {\npublic:\n    int same(int x) {\n        return x +;\n    }\n};";

            var o = await ExecuteAsync(sig, language, code, "1");

            Assert.False(o.Compile.Success);
            Assert.Contains("error:", o.Compile.Message);
            Assert.Contains("main.cpp:4:", o.Compile.Message);
            Assert.DoesNotContain("brik-judge", o.Compile.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(@"slots\", o.Compile.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(o.Run);
        }

        [DriverTheory]
        [InlineData(Language.CSharp)]
        public async Task CSharp_UserMainInsideSolution_DoesNotBreakDriver(Language language)
        {
            var code = Solution(TwoSum, language, TwoSumCs);
            var close = code.LastIndexOf('}');
            code = code.Substring(0, close) + "    static void Main() { System.Console.WriteLine(\"user main\"); }\n}";

            var o = await ExecuteAsync(TwoSum, language, code, "[2,7,11,15]\n9");

            Assert.True(o.Compile.Success, o.Compile.Message);
            Assert.Equal("[0,1]", OutputComparer.Normalize(o.Run.Stdout));
        }

        [DriverTheory]
        [InlineData(Language.Python)]
        public async Task Python_SyntaxError_ExitsNonZero(Language language)
        {
            var o = await ExecuteAsync(TwoSum, language, "class Solution:\n    def twoSum(self, nums, target):\n        return [", "[1]\n1");

            Assert.True(o.Compile.Success);
            Assert.NotEqual(0, o.Run.ExitCode);
            Assert.Equal(string.Empty, o.Run.Stdout.Trim());
        }

        [DriverTheory]
        [InlineData(TwoSumCpp, Verdict.Accepted, 2, null)]
        [InlineData("return {0,1};", Verdict.WrongAnswer, 1, 2)]
        [InlineData("return invalid_token;", Verdict.CompilationError, 0, null)]
        [InlineData("throw std::runtime_error(\"boom\");", Verdict.RuntimeError, 0, 1)]
        [InlineData("volatile int k = 0; while (true) k++; return {};", Verdict.TimeLimitExceeded, 0, 1)]
        public async Task Cpp_JudgeService_ClassifiesVerdict(string body, Verdict expectedVerdict, int expectedPassed, int? expectedFailedSample)
        {
            var problem = Problem.Create("Two Sum", Slug.Create("two-sum"), "Find indices.", Difficulty.Easy, TwoSum, 1000, 256, DomainTestHelper.Now)
                .WithId(1);
            problem.AddTestCase("[2,7,11,15]\n9", "[0,1]", false, 1, DomainTestHelper.Now);
            problem.AddTestCase("[3,2,4]\n6", "[1,2]", false, 2, DomainTestHelper.Now);

            var submission = Submission.Create(1, 1, Language.Cpp, SubmissionKind.Submit, Solution(TwoSum, Language.Cpp, body), DomainTestHelper.Now)
                .WithId(10);
            submission.StartJudging();

            var submissions = new FakeJudgeSubmissionRepository { Stored = submission };
            var problems = new FakeJudgeProblemRepository { Stored = problem };
            var service = new JudgeService(
                submissions,
                problems,
                _runner,
                _builder,
                new FunctionSignatureParser(),
                new FakeJudgeUnitOfWork(),
                new FakeJudgeClock());

            await service.JudgeAsync(10, CancellationToken.None);

            Assert.Equal(SubmissionStatus.Completed, submission.Status);
            Assert.Equal(expectedVerdict, submission.Verdict);
            Assert.Equal(expectedPassed, submission.PassedTests);
            Assert.Equal(2, submission.TotalTests);
            Assert.Equal(expectedFailedSample, submission.FailedSampleOrder);
        }

        [DriverTheory]
        [InlineData(Language.Cpp)]
        public async Task Cpp_SensitiveInclude_IsCompileError_WithoutLeakingJudgePaths(Language language)
        {
            var sig = Sig("same", P("x", "int"), "int");
            const string code = "#include \"C:/brik-judge/slots/0/does-not-exist.h\"\nclass Solution {\npublic:\n    int same(int x) { return x; }\n};";

            var o = await ExecuteAsync(sig, language, code, "1");

            Assert.False(o.Compile.Success);
            Assert.DoesNotContain("brik-judge", o.Compile.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(@"slots\", o.Compile.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(o.Run);
        }
    }
}
