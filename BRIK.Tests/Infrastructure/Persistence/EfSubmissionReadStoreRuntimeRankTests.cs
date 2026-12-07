using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Submissions;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public sealed class EfSubmissionReadStoreRuntimeRankTests
    {
        private static readonly DateTime T = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfSubmissionReadStoreRuntimeRankTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_NoOtherSubmissions_ReturnsEmpty()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(0, counts.OthersCount);
            Assert.Equal(0, counts.SlowerCount);
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_AC1_ThreeSlowerOfFour()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);
            AddOthers(problemId, Language.Python, 120, 130, 150, 80);

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(4, counts.OthersCount);
            Assert.Equal(3, counts.SlowerCount);
            Assert.Equal(75.0, RuntimePercentile.Compute(counts.SlowerCount, counts.OthersCount));
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_AC3_EqualRuntimeIsNotSlower()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);
            AddOthers(problemId, Language.Python, 100, 110, 150, 80);

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(4, counts.OthersCount);
            Assert.Equal(1, counts.SlowerCount);
            Assert.Equal(25.0, RuntimePercentile.Compute(counts.SlowerCount, counts.OthersCount));
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_ExcludesTheViewedSubmission()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 500);

            // Counted against a runtime lower than itself: it would be "slower" if not excluded.
            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 100);

            Assert.Equal(0, counts.OthersCount);
            Assert.Equal(0, counts.SlowerCount);
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_OwnOtherAcceptedSubmissionIsCounted()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);
            AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 200);

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(1, counts.OthersCount);
            Assert.Equal(1, counts.SlowerCount);
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_DifferentLanguageOrProblem_NotCounted()
        {
            int problemId = SeedProblem();
            int otherProblemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);
            AddSubmission(userId, problemId, Language.Cpp, SubmissionKind.Submit, Verdict.Accepted, 999);
            AddSubmission(userId, otherProblemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 999);

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(0, counts.OthersCount);
            Assert.Equal(0, counts.SlowerCount);
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_RunWrongAnswerPendingRunningNullRuntime_NotCounted()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);

            AddSubmission(userId, problemId, Language.Python, SubmissionKind.Run, Verdict.Accepted, 999);
            AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.WrongAnswer, 999);
            using (AppDbContext db = _fx.CreateContext())
            {
                Submission pending = Submission.Create(userId, problemId, Language.Python, SubmissionKind.Submit, "p", T);
                Submission running = Submission.Create(userId, problemId, Language.Python, SubmissionKind.Submit, "r", T);
                running.StartJudging();
                db.Submissions.Add(pending);
                db.Submissions.Add(running);
                db.SaveChanges();
            }

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(0, counts.OthersCount);
            Assert.Equal(0, counts.SlowerCount);
        }

        [Fact]
        public async Task CountAcceptedRuntimeRank_AllEqualRuntime_SlowerIsZeroOthersCounted()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int current = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);
            AddOthers(problemId, Language.Python, 110, 110);

            RuntimeRankCounts counts = await CountAsync(current, problemId, Language.Python, 110);

            Assert.Equal(2, counts.OthersCount);
            Assert.Equal(0, counts.SlowerCount);
        }

        [Fact]
        public async Task GetDetailById_WithoutSourceCode_ReturnsNullSourceCodeButOtherFields()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int id = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110);

            SubmissionDetailDto dto;
            using (AppDbContext db = _fx.CreateContext())
            {
                dto = await new EfSubmissionReadStore(db).GetDetailByIdAsync(id, false, CancellationToken.None);
            }

            Assert.NotNull(dto);
            Assert.Null(dto.SourceCode);
            Assert.Equal(id, dto.Id);
            Assert.Equal(userId, dto.UserId);
            Assert.Equal(problemId, dto.ProblemId);
            Assert.Equal(110, dto.RuntimeMs);
            Assert.Equal(Verdict.Accepted, dto.Verdict);
        }

        [Fact]
        public async Task GetDetailById_WithSourceCode_ReturnsStoredSource()
        {
            int problemId = SeedProblem();
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int id = AddSubmission(userId, problemId, Language.Python, SubmissionKind.Submit, Verdict.Accepted, 110, "print('tiếng Việt')");

            SubmissionDetailDto dto;
            using (AppDbContext db = _fx.CreateContext())
            {
                dto = await new EfSubmissionReadStore(db).GetDetailByIdAsync(id, true, CancellationToken.None);
            }

            Assert.Equal("print('tiếng Việt')", dto.SourceCode);
        }

        [Fact]
        public async Task GetDetailById_UnknownId_ReturnsNull()
        {
            SubmissionDetailDto dto;
            using (AppDbContext db = _fx.CreateContext())
            {
                dto = await new EfSubmissionReadStore(db).GetDetailByIdAsync(int.MaxValue, true, CancellationToken.None);
            }

            Assert.Null(dto);
        }

        private async Task<RuntimeRankCounts> CountAsync(int excludeId, int problemId, Language language, int runtimeMs)
        {
            using (AppDbContext db = _fx.CreateContext())
            {
                return await new EfSubmissionReadStore(db)
                    .CountAcceptedRuntimeRankAsync(excludeId, problemId, language, runtimeMs, CancellationToken.None);
            }
        }

        private int SeedProblem()
        {
            return _fx.SaveProblem(DatabaseFixture.NewProblem());
        }

        private void AddOthers(int problemId, Language language, params int[] runtimes)
        {
            foreach (int runtime in runtimes)
            {
                int otherUser = _fx.SaveUser(DatabaseFixture.NewUser());
                AddSubmission(otherUser, problemId, language, SubmissionKind.Submit, Verdict.Accepted, runtime);
            }
        }

        private int AddSubmission(int userId, int problemId, Language language, SubmissionKind kind, Verdict verdict, int runtimeMs, string source = "code")
        {
            using (AppDbContext db = _fx.CreateContext())
            {
                Submission s = Submission.Create(userId, problemId, language, kind, source, T);
                s.StartJudging();
                bool accepted = verdict == Verdict.Accepted;
                s.Complete(verdict, accepted ? 5 : 2, 5, runtimeMs, accepted ? (int?)null : 1, null, T);
                db.Submissions.Add(s);
                db.SaveChanges();
                return s.Id;
            }
        }
    }
}
