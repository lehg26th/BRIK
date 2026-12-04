using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Submissions;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using Xunit;

namespace BRIK.Tests.Application.Submissions
{
    public class SubmissionServiceTests
    {
        [Fact]
        public async Task SubmitAsync_PublishedProblem_CreatesPendingSubmit()
        {
            var submissions = new FakeSubmissionRepository { RecentCount = 0 };
            var unitOfWork = new FakeUnitOfWork();
            var service = CreateService(true, submissions, unitOfWork);

            Result<SubmissionPendingDto> result = await service.SubmitAsync(
                new SubmissionRequest(9, Language.Python, "print(1)"), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(SubmissionStatus.Pending, result.Value.Status);
            Assert.Equal(SubmissionKind.Submit, result.Value.Kind);
            Assert.Single(submissions.Added);
            Assert.Equal(SubmissionStatus.Pending, submissions.Added[0].Status);
            Assert.Equal(1, unitOfWork.SaveCount);
        }

        [Fact]
        public async Task RunAsync_PublishedProblem_CreatesPendingRun()
        {
            var submissions = new FakeSubmissionRepository();
            var service = CreateService(true, submissions, new FakeUnitOfWork());

            Result<SubmissionPendingDto> result = await service.RunAsync(
                new SubmissionRequest(9, Language.Cpp, "int main() {}"), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(SubmissionKind.Run, result.Value.Kind);
            Assert.Equal(SubmissionStatus.Pending, result.Value.Status);
        }

        [Fact]
        public async Task SubmitAsync_UnpublishedProblem_DoesNotCreateSubmission()
        {
            var submissions = new FakeSubmissionRepository();
            var service = CreateService(false, submissions, new FakeUnitOfWork());

            Result<SubmissionPendingDto> result = await service.SubmitAsync(
                new SubmissionRequest(9, Language.Python, "print(1)"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Empty(submissions.Added);
        }

        [Fact]
        public async Task SubmitAsync_FifthSubmissionIsAllowed_SixthIsRateLimited()
        {
            var submissions = new FakeSubmissionRepository { RecentCount = 4 };
            var service = CreateService(true, submissions, new FakeUnitOfWork());

            Result<SubmissionPendingDto> fifth = await service.SubmitAsync(
                new SubmissionRequest(9, Language.Python, "print(1)"), CancellationToken.None);
            submissions.RecentCount = 5;
            Result<SubmissionPendingDto> sixth = await service.RunAsync(
                new SubmissionRequest(9, Language.Python, "print(1)"), CancellationToken.None);

            Assert.True(fifth.IsSuccess);
            Assert.True(sixth.IsFailure);
            Assert.Equal(ErrorType.RateLimited, sixth.Error.Type);
            Assert.Equal(1, submissions.Added.Count);
        }

        private static ISubmissionService CreateService(
            bool published,
            FakeSubmissionRepository submissions,
            FakeUnitOfWork unitOfWork)
        {
            return new SubmissionService(
                new FakeCurrentUser(7),
                new FakeProblemRepository(published),
                submissions,
                unitOfWork,
                new FakeClock());
        }

        private sealed class FakeCurrentUser : ICurrentUser
        {
            public FakeCurrentUser(int userId) { UserId = userId; }
            public bool IsAuthenticated { get { return true; } }
            public int? UserId { get; private set; }
            public string UserName { get { return "tester"; } }
            public bool IsAdmin { get { return false; } }
        }

        private sealed class FakeClock : IClock
        {
            public DateTime UtcNow { get { return new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc); } }
        }

        private sealed class FakeProblemRepository : IProblemRepository
        {
            private readonly bool _published;
            public FakeProblemRepository(bool published) { _published = published; }
            public Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult(_published);
            }
            public Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<bool> ExistsBySlugAsync(BRIK.Domain.ValueObjects.Slug slug, int? excludeProblemId, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public void Add(Problem problem) { throw new NotImplementedException(); }
            public void DeleteTestCase(TestCase testCase) { throw new NotImplementedException(); }
        }

        private sealed class FakeSubmissionRepository : ISubmissionRepository
        {
            public int RecentCount { get; set; }
            public List<Submission> Added { get; } = new List<Submission>();
            public Task<int> CountSinceAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken)
            {
                return Task.FromResult(RecentCount);
            }
            public void Add(Submission submission)
            {
                Added.Add(submission);
            }
            public Task<Submission> GetByIdAsync(int id, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<bool> HasAcceptedSubmitAsync(int userId, int problemId, CancellationToken cancellationToken) { throw new NotImplementedException(); }
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }
            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                SaveCount++;
                return Task.FromResult(1);
            }
        }
    }
}
