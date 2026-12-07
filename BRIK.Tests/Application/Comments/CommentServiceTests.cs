using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Comments;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Domain.ValueObjects;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Comments
{
    public class CommentServiceTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        private static CommentService CreateService(
            FakeCommentRepository comments = null,
            FakeSubmissionRepository submissions = null,
            FakeProblemRepository problems = null,
            FakeCommentReadStore readStore = null,
            FakeUnitOfWork uow = null,
            FakeCurrentUser user = null,
            FakeClock clock = null,
            FakeRateLimiter rateLimiter = null)
        {
            return new CommentService(
                comments ?? new FakeCommentRepository(),
                submissions ?? new FakeSubmissionRepository(),
                problems ?? new FakeProblemRepository(),
                readStore ?? new FakeCommentReadStore(),
                uow ?? new FakeUnitOfWork(),
                user ?? new FakeCurrentUser { IsAuthenticated = true, UserId = 10, UserName = "An Le" },
                clock ?? new FakeClock { UtcNow = Now },
                rateLimiter ?? new FakeRateLimiter());
        }

        [Fact]
        public async Task CreateAsync_Unauthenticated_ReturnsForbidden()
        {
            var service = CreateService(user: new FakeCurrentUser { IsAuthenticated = false, UserId = null });

            var result = await service.CreateAsync(1, "hello", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }

        [Fact]
        public async Task CreateAsync_ProblemNotPublished_ReturnsNotFound()
        {
            var problems = new FakeProblemRepository { Published = false };
            var service = CreateService(problems: problems);

            var result = await service.CreateAsync(99, "hello", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task CreateAsync_UserWithoutAcceptedSubmit_ReturnsForbidden()
        {
            var submissions = new FakeSubmissionRepository { Accepted = false };
            var service = CreateService(submissions: submissions);

            var result = await service.CreateAsync(1, "hello", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }

        [Fact]
        public async Task CreateAsync_ValidAcceptedUser_SavesAndReturnsId()
        {
            var comments = new FakeCommentRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(comments: comments, uow: uow);

            var result = await service.CreateAsync(1, "  My solution  ", CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, comments.Added.Count);
            Assert.Equal("My solution", comments.Added[0].Body);
            Assert.Equal(1, comments.Added[0].ProblemId);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_BlankBody_ReturnsValidationAndReleasesRateLimit()
        {
            var rateLimiter = new FakeRateLimiter();
            var service = CreateService(rateLimiter: rateLimiter);

            var result = await service.CreateAsync(1, "   ", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(1, rateLimiter.ReleasedCount);
        }

        [Fact]
        public async Task CreateAsync_RateLimited_ReturnsRateLimitedError()
        {
            var rateLimiter = new FakeRateLimiter { Allow = false };
            var service = CreateService(rateLimiter: rateLimiter);

            var result = await service.CreateAsync(1, "hello", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.RateLimited, result.Error.Type);
        }

        [Fact]
        public async Task ReplyAsync_UserWithoutAcceptedSubmit_ReturnsForbidden()
        {
            var root = Comment.Create(5, 20, "root", Now).WithId(100);
            var comments = new FakeCommentRepository(root);
            var submissions = new FakeSubmissionRepository { Accepted = false };
            var service = CreateService(comments: comments, submissions: submissions);

            var result = await service.ReplyAsync(100, "reply", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }

        [Fact]
        public async Task ReplyAsync_ToReply_ReturnsValidationError_BR15()
        {
            var root = Comment.Create(5, 20, "root", Now).WithId(100);
            var reply = root.Reply(21, "first reply", Now).WithId(101);
            var comments = new FakeCommentRepository(root, reply);
            var service = CreateService(comments: comments);

            var result = await service.ReplyAsync(101, "nested reply", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.CommentReplyDepth, result.Error.Code);
        }

        [Fact]
        public async Task ReplyAsync_ValidRoot_CreatesOneLevelReply()
        {
            var root = Comment.Create(5, 20, "root", Now).WithId(100);
            var comments = new FakeCommentRepository(root);
            var service = CreateService(comments: comments);

            var result = await service.ReplyAsync(100, "reply body", CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, comments.Added.Count);
            Assert.Equal(100, comments.Added[0].ParentId);
            Assert.Equal(5, comments.Added[0].ProblemId);
        }

        [Fact]
        public async Task EditAsync_NonAuthor_ReturnsForbidden()
        {
            var comment = Comment.Create(1, 99, "original", Now).WithId(10);
            var comments = new FakeCommentRepository(comment);
            var service = CreateService(comments: comments, user: new FakeCurrentUser { IsAuthenticated = true, UserId = 10 });

            var result = await service.EditAsync(10, "edited", Now.Ticks > 0 ? CancellationToken.None : CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }

        [Fact]
        public async Task EditAsync_Author_UpdatesBodyAndSaves()
        {
            var comment = Comment.Create(1, 10, "original", Now).WithId(10);
            var comments = new FakeCommentRepository(comment);
            var uow = new FakeUnitOfWork();
            var service = CreateService(comments: comments, uow: uow);

            var result = await service.EditAsync(10, "edited", CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal("edited", comment.Body);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task DeleteAsync_AdminDeletesOthersComment_Succeeds()
        {
            var comment = Comment.Create(1, 99, "original", Now).WithId(10);
            var comments = new FakeCommentRepository(comment);
            var service = CreateService(
                comments: comments,
                user: new FakeCurrentUser { IsAuthenticated = true, UserId = 1, IsAdmin = true });

            var result = await service.DeleteAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(comment.IsDeleted);
        }

        [Fact]
        public async Task GetThreadAsync_AuthenticatedWithAc_SetsCanCommentTrue()
        {
            var readStore = new FakeCommentReadStore
            {
                Thread = new CommentThreadDto(3, 0, new CommentItemDto[0])
            };
            var submissions = new FakeSubmissionRepository { Accepted = true };
            var service = CreateService(readStore: readStore, submissions: submissions);

            var view = await service.GetThreadAsync(3, CancellationToken.None);

            Assert.True(view.IsAuthenticated);
            Assert.True(view.CanComment);
            Assert.Equal("AL", view.CurrentUserInitials);
            Assert.Equal(3, view.Thread.ProblemId);
        }

        [Fact]
        public async Task GetThreadAsync_AuthenticatedWithoutAc_SetsCanCommentFalse()
        {
            var submissions = new FakeSubmissionRepository { Accepted = false };
            var service = CreateService(submissions: submissions);

            var view = await service.GetThreadAsync(3, CancellationToken.None);

            Assert.True(view.IsAuthenticated);
            Assert.False(view.CanComment);
        }

        private sealed class FakeCommentRepository : ICommentRepository
        {
            private readonly Dictionary<int, Comment> _store = new Dictionary<int, Comment>();
            private int _nextId = 1000;

            public FakeCommentRepository(params Comment[] seed)
            {
                foreach (var c in seed)
                {
                    _store[c.Id] = c;
                }
            }

            public List<Comment> Added { get; private set; } = new List<Comment>();

            public Task<Comment> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                Comment c;
                _store.TryGetValue(id, out c);
                return Task.FromResult(c);
            }

            public void Add(Comment comment)
            {
                comment.WithId(_nextId++);
                _store[comment.Id] = comment;
                Added.Add(comment);
            }
        }

        private sealed class FakeSubmissionRepository : ISubmissionRepository
        {
            public bool Accepted { get; set; } = true;

            public Task<Submission> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult<Submission>(null);
            }

            public void Add(Submission submission) { }

            public Task<int> CountSinceAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken)
            {
                return Task.FromResult(0);
            }

            public Task<bool> HasAcceptedSubmitAsync(int userId, int problemId, CancellationToken cancellationToken)
            {
                return Task.FromResult(Accepted);
            }
        }

        private sealed class FakeProblemRepository : IProblemRepository
        {
            public bool Published { get; set; } = true;

            public Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult<Problem>(null);
            }

            public Task<bool> ExistsBySlugAsync(Slug slug, int? excludeProblemId, CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }

            public Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult(Published);
            }

            public void Add(Problem problem) { }

            public void DeleteTestCase(TestCase testCase) { }
        }

        private sealed class FakeCommentReadStore : ICommentReadStore
        {
            public CommentThreadDto Thread { get; set; } = new CommentThreadDto(1, 0, new CommentItemDto[0]);

            public Task<CommentThreadDto> GetThreadAsync(int problemId, int? currentUserId, bool isAdmin, CancellationToken cancellationToken)
            {
                return Task.FromResult(Thread);
            }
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

        private sealed class FakeCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class FakeClock : IClock
        {
            public DateTime UtcNow { get; set; }
        }

        private sealed class FakeRateLimiter : IRateLimiter
        {
            public bool Allow { get; set; } = true;
            public int ReleasedCount { get; private set; }

            public bool TryAcquire(string key, int limit, TimeSpan window)
            {
                return Allow;
            }

            public void Release(string key)
            {
                ReleasedCount++;
            }
        }
    }
}
