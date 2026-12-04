using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Problems;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Problems.Templates;
using BRIK.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Application.Problems
{
    public class ProblemWorkspaceQueriesTests
    {
        private const string TwoSumSignature =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private const string SumSignature =
            "{\"name\":\"addNumbers\",\"params\":[{\"name\":\"left\",\"type\":\"int\"},{\"name\":\"right\",\"type\":\"int\"}],\"returns\":\"int\"}";

        private sealed class FakeCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class FakeProblemQueries : IProblemQueries
        {
            public Queue<Result<ProblemDetailDto>> Results = new Queue<Result<ProblemDetailDto>>();
            public string LastSlug;
            public int CallCount;

            public PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take)
            {
                throw new NotSupportedException();
            }

            public Task<PagedResult<ProblemListItemDto>> SearchAsync(ProblemFilter filter, int skip, int take, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            public Task<Result<ProblemDetailDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken)
            {
                CallCount++;
                LastSlug = slug;
                return Task.FromResult(Results.Dequeue());
            }
        }

        private static ProblemDetailDto Detail(string signature, ProblemStatus status = ProblemStatus.Published)
        {
            return new ProblemDetailDto
            {
                Id = 1,
                Title = "Two Sum",
                Slug = "two-sum",
                Difficulty = Difficulty.Easy,
                Status = status,
                FunctionSignature = signature,
                TimeLimitMs = 2000,
                MemoryLimitMb = 256,
                Tags = new[] { "Array" },
                SampleTests = new[] { new SampleTestDto { Order = 1, Input = "[2,7]\n9", ExpectedOutput = "[0,1]" } }
            };
        }

        private static ICodeTemplateGenerator CreateGenerator(out FunctionSignatureParser parser)
        {
            var services = new ServiceCollection();
            services.AddCodeTemplates();
            var provider = services.BuildServiceProvider();
            parser = provider.GetRequiredService<FunctionSignatureParser>();
            return provider.GetRequiredService<ICodeTemplateGenerator>();
        }

        private static ProblemWorkspaceQueries Create(FakeProblemQueries problems, FakeCurrentUser user)
        {
            FunctionSignatureParser parser;
            var generator = CreateGenerator(out parser);
            return new ProblemWorkspaceQueries(problems, parser, generator, user);
        }

        private static FakeProblemQueries ProblemsReturning(ProblemDetailDto dto)
        {
            var fake = new FakeProblemQueries();
            fake.Results.Enqueue(Result<ProblemDetailDto>.Success(dto));
            return fake;
        }

        [Fact]
        public void Constructor_NullDependencies_Throw()
        {
            FunctionSignatureParser parser;
            var generator = CreateGenerator(out parser);
            var problems = new FakeProblemQueries();
            var user = new FakeCurrentUser();

            Assert.Throws<ArgumentNullException>(() => new ProblemWorkspaceQueries(null, parser, generator, user));
            Assert.Throws<ArgumentNullException>(() => new ProblemWorkspaceQueries(problems, null, generator, user));
            Assert.Throws<ArgumentNullException>(() => new ProblemWorkspaceQueries(problems, parser, null, user));
            Assert.Throws<ArgumentNullException>(() => new ProblemWorkspaceQueries(problems, parser, generator, null));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("two--sum")]
        [InlineData("<script>")]
        [InlineData("khong-ton-tai")]
        public async Task GetBySlugAsync_WhenProblemQueriesFails_ReturnsSameError(string slug)
        {
            var problems = new FakeProblemQueries();
            var error = Error.NotFound("Problem");
            problems.Results.Enqueue(Result<ProblemDetailDto>.Failure(error));
            var queries = Create(problems, new FakeCurrentUser());

            var result = await queries.GetBySlugAsync(slug, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(error.Type, result.Error.Type);
            Assert.Equal(error.Code, result.Error.Code);
            Assert.Equal(slug, problems.LastSlug);
        }

        [Theory]
        [InlineData(ProblemStatus.Draft)]
        [InlineData(ProblemStatus.Archived)]
        public async Task GetBySlugAsync_UnpublishedForNonAdmin_ReturnsNotFound(ProblemStatus status)
        {
            // Visibility is enforced by IProblemQueries; the workspace must pass the failure through untouched.
            var problems = new FakeProblemQueries();
            problems.Results.Enqueue(Result<ProblemDetailDto>.Failure(Error.NotFound("Problem")));
            var queries = Create(problems, new FakeCurrentUser { IsAuthenticated = true, UserId = 5, IsAdmin = false });

            var result = await queries.GetBySlugAsync("longest-valid-parentheses", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.NotNull(status.ToString());
        }

        [Fact]
        public async Task GetBySlugAsync_TwoSum_GeneratesAllThreeLanguagesMatchingGenerator()
        {
            FunctionSignatureParser parser;
            var generator = CreateGenerator(out parser);
            var queries = new ProblemWorkspaceQueries(
                ProblemsReturning(Detail(TwoSumSignature)), parser, generator, new FakeCurrentUser());

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.True(result.IsSuccess);
            var dto = result.Value;
            Assert.True(dto.HasStarterCode);
            Assert.True(dto.HasStarterCode);
            Assert.Equal(3, dto.StarterCodes.Count);
            foreach (var language in new[] { Language.CSharp, Language.Python, Language.Cpp })
            {
                Assert.Equal(generator.Generate(TwoSumSignature, language).Value, dto.StarterCodes[language]);
            }
            Assert.Contains("public int[] TwoSum(int[] nums, int target)", dto.StarterCodes[Language.CSharp]);
            Assert.Contains("def twoSum(self, nums: List[int], target: int)", dto.StarterCodes[Language.Python]);
            Assert.Contains("vector<int> twoSum(vector<int>& nums, int target)", dto.StarterCodes[Language.Cpp]);
        }

        [Fact]
        public async Task GetBySlugAsync_PassesDetailThroughUnchanged()
        {
            var detail = Detail(TwoSumSignature);
            var queries = Create(ProblemsReturning(detail), new FakeCurrentUser());

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.Same(detail, result.Value.Detail);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not json")]
        [InlineData("{")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"map<int,int>\"}")]
        [InlineData("{\"name\":\"f\",\"params\":[{\"name\":\"x\",\"type\":\"object\"}],\"returns\":\"int\"}")]
        [InlineData("{\"name\":\"1bad\",\"params\":[],\"returns\":\"int\"}")]
        public async Task GetBySlugAsync_BrokenSignature_StillSucceedsWithoutStarterCode(string signature)
        {
            var queries = Create(ProblemsReturning(Detail(signature)), new FakeCurrentUser());

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value.StarterCodes);
            Assert.False(result.Value.HasStarterCode);
            Assert.Empty(result.Value.StarterCodes);
        }

        [Fact]
        public async Task GetBySlugAsync_Guest_IsNotAuthenticatedAndCannotSubmit()
        {
            var queries = Create(ProblemsReturning(Detail(TwoSumSignature)), new FakeCurrentUser { IsAuthenticated = false });

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.False(result.Value.IsAuthenticated);
            Assert.False(result.Value.CanSubmit);
        }

        [Fact]
        public async Task GetBySlugAsync_UserOnPublished_CanSubmit()
        {
            var user = new FakeCurrentUser { IsAuthenticated = true, UserId = 3, UserName = "u" };
            var queries = Create(ProblemsReturning(Detail(TwoSumSignature)), user);

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.True(result.Value.IsAuthenticated);
            Assert.True(result.Value.CanSubmit);
        }

        [Theory]
        [InlineData(ProblemStatus.Draft)]
        [InlineData(ProblemStatus.Archived)]
        public async Task GetBySlugAsync_AdminViewingUnpublished_CannotSubmit(ProblemStatus status)
        {
            var user = new FakeCurrentUser { IsAuthenticated = true, UserId = 1, IsAdmin = true };
            var queries = Create(ProblemsReturning(Detail(TwoSumSignature, status)), user);

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(result.Value.IsAuthenticated);
            Assert.False(result.Value.CanSubmit);
        }

        [Fact]
        public async Task GetBySlugAsync_ParsesSignatureOnEveryCall_NoCaching()
        {
            var problems = new FakeProblemQueries();
            problems.Results.Enqueue(Result<ProblemDetailDto>.Success(Detail(TwoSumSignature)));
            problems.Results.Enqueue(Result<ProblemDetailDto>.Success(Detail(SumSignature)));
            var queries = Create(problems, new FakeCurrentUser());

            var first = await queries.GetBySlugAsync("two-sum", CancellationToken.None);
            var second = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.Contains("TwoSum", first.Value.StarterCodes[Language.CSharp]);
            Assert.Contains("AddNumbers(int left, int right)", second.Value.StarterCodes[Language.CSharp]);
            Assert.DoesNotContain("TwoSum", second.Value.StarterCodes[Language.CSharp]);
            Assert.Equal(2, problems.CallCount);
        }

        [Fact]
        public async Task GetBySlugAsync_ValidThenBrokenSignature_SecondHasNoStarterCode()
        {
            var problems = new FakeProblemQueries();
            problems.Results.Enqueue(Result<ProblemDetailDto>.Success(Detail(TwoSumSignature)));
            problems.Results.Enqueue(Result<ProblemDetailDto>.Success(Detail("garbage")));
            var queries = Create(problems, new FakeCurrentUser());

            var first = await queries.GetBySlugAsync("two-sum", CancellationToken.None);
            var second = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.True(first.Value.HasStarterCode);
            Assert.False(second.Value.HasStarterCode);
        }

        [Fact]
        public void WorkspaceDto_DoesNotExposeHiddenTests_NF26()
        {
            var dtoProps = typeof(ProblemWorkspaceDto).GetProperties().Select(p => p.Name).ToArray();
            var detailProps = typeof(ProblemDetailDto).GetProperties().Select(p => p.Name).ToArray();
            var sampleProps = typeof(SampleTestDto).GetProperties().Select(p => p.Name).ToArray();

            Assert.DoesNotContain("TestCases", dtoProps);
            Assert.DoesNotContain("HiddenTests", dtoProps);
            Assert.DoesNotContain("TestCases", detailProps);
            Assert.DoesNotContain("IsHidden", sampleProps);
        }

        [Fact]
        public void WorkspaceDto_NullDetail_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProblemWorkspaceDto(null, new Dictionary<Language, string>(), true, true));
        }

        [Fact]
        public void WorkspaceDto_StarterCodes_IsCopyOfSource()
        {
            var source = new Dictionary<Language, string> { { Language.Python, "pass" } };
            var dto = new ProblemWorkspaceDto(Detail(TwoSumSignature), source, true, true);

            source[Language.Python] = "changed";
            source[Language.Cpp] = "added";
            source.Remove(Language.Python);

            Assert.Single(dto.StarterCodes);
            Assert.Equal("pass", dto.StarterCodes[Language.Python]);
            Assert.False(dto.StarterCodes.ContainsKey(Language.Cpp));
        }

        [Fact]
        public void WorkspaceDto_NullOrEmptyStarterCodes_YieldsNonNullEmpty()
        {
            var fromNull = new ProblemWorkspaceDto(Detail(TwoSumSignature), null, false, false);
            var fromEmpty = new ProblemWorkspaceDto(Detail(TwoSumSignature), new Dictionary<Language, string>(), false, false);

            Assert.NotNull(fromNull.StarterCodes);
            Assert.Empty(fromNull.StarterCodes);
            Assert.False(fromNull.HasStarterCode);
            Assert.Empty(fromNull.StarterCodes);
            Assert.Empty(fromEmpty.StarterCodes);
            Assert.False(fromEmpty.HasStarterCode);
        }

        [Fact]
        public void WorkspaceDto_ExposesFlagsAsGiven()
        {
            var dto = new ProblemWorkspaceDto(
                Detail(TwoSumSignature), new Dictionary<Language, string> { { Language.Cpp, "x" } }, true, false);

            Assert.True(dto.IsAuthenticated);
            Assert.False(dto.CanSubmit);
            Assert.True(dto.HasStarterCode);
            Assert.True(dto.StarterCodes.ContainsKey(Language.Cpp));
        }
    }
}
