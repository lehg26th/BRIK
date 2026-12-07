using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Comments
{
    public sealed class CommentService : ICommentService
    {
        public const int MaxCommentsPerMinute = 5;
        public static readonly TimeSpan CommentWindow = TimeSpan.FromMinutes(1);

        private readonly ICommentRepository _comments;
        private readonly ISubmissionRepository _submissions;
        private readonly IProblemRepository _problems;
        private readonly ICommentReadStore _readStore;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUser _currentUser;
        private readonly IClock _clock;
        private readonly IRateLimiter _rateLimiter;

        public CommentService(
            ICommentRepository comments,
            ISubmissionRepository submissions,
            IProblemRepository problems,
            ICommentReadStore readStore,
            IUnitOfWork unitOfWork,
            ICurrentUser currentUser,
            IClock clock,
            IRateLimiter rateLimiter)
        {
            if (comments == null) throw new ArgumentNullException("comments");
            if (submissions == null) throw new ArgumentNullException("submissions");
            if (problems == null) throw new ArgumentNullException("problems");
            if (readStore == null) throw new ArgumentNullException("readStore");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (clock == null) throw new ArgumentNullException("clock");
            if (rateLimiter == null) throw new ArgumentNullException("rateLimiter");

            _comments = comments;
            _submissions = submissions;
            _problems = problems;
            _readStore = readStore;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _clock = clock;
            _rateLimiter = rateLimiter;
        }

        public async Task<CommentThreadViewDto> GetThreadAsync(int problemId, CancellationToken cancellationToken)
        {
            bool isAuthenticated = _currentUser.IsAuthenticated && _currentUser.UserId.HasValue && _currentUser.UserId.Value > 0;
            int? currentUserId = isAuthenticated ? _currentUser.UserId : null;

            CommentThreadDto thread = await _readStore.GetThreadAsync(
                problemId,
                currentUserId,
                _currentUser.IsAdmin,
                cancellationToken).ConfigureAwait(false);

            bool canComment = false;
            if (isAuthenticated)
            {
                canComment = await _submissions.HasAcceptedSubmitAsync(
                    currentUserId.Value,
                    problemId,
                    cancellationToken).ConfigureAwait(false);
            }

            string userName = _currentUser.UserName ?? string.Empty;
            string initials = BuildInitials(userName);

            return new CommentThreadViewDto(
                thread,
                isAuthenticated,
                canComment,
                userName,
                initials);
        }

        public async Task<Result<int>> CreateAsync(int problemId, string body, CancellationToken cancellationToken)
        {
            int? userId = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated || !userId.HasValue || userId.Value <= 0)
            {
                return Result<int>.Failure(Error.Forbidden());
            }

            if (!await _problems.IsPublishedAsync(problemId, cancellationToken).ConfigureAwait(false))
            {
                return Result<int>.Failure(Error.NotFound("Problem"));
            }

            if (!await _submissions.HasAcceptedSubmitAsync(userId.Value, problemId, cancellationToken).ConfigureAwait(false))
            {
                return Result<int>.Failure(Error.Forbidden());
            }

            string rateKey = "comment:user:" + userId.Value.ToString(CultureInfo.InvariantCulture);
            if (!_rateLimiter.TryAcquire(rateKey, MaxCommentsPerMinute, CommentWindow))
            {
                return Result<int>.Failure(Error.RateLimited(
                    CommentErrorCodes.RateLimitExceeded,
                    "Bạn bình luận quá nhanh. Vui lòng thử lại sau 1 phút."));
            }

            try
            {
                Comment comment = Comment.Create(problemId, userId.Value, body, _clock.UtcNow);
                _comments.Add(comment);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result<int>.Success(comment.Id);
            }
            catch (DomainException ex)
            {
                _rateLimiter.Release(rateKey);
                return Result<int>.Failure(DomainErrorMessages.ToError(ex));
            }
        }

        public async Task<Result<int>> ReplyAsync(int parentCommentId, string body, CancellationToken cancellationToken)
        {
            int? userId = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated || !userId.HasValue || userId.Value <= 0)
            {
                return Result<int>.Failure(Error.Forbidden());
            }

            Comment parent = await _comments.GetByIdAsync(parentCommentId, cancellationToken).ConfigureAwait(false);
            if (parent == null)
            {
                return Result<int>.Failure(Error.NotFound("Comment"));
            }

            if (!await _submissions.HasAcceptedSubmitAsync(userId.Value, parent.ProblemId, cancellationToken).ConfigureAwait(false))
            {
                return Result<int>.Failure(Error.Forbidden());
            }

            string rateKey = "comment:user:" + userId.Value.ToString(CultureInfo.InvariantCulture);
            if (!_rateLimiter.TryAcquire(rateKey, MaxCommentsPerMinute, CommentWindow))
            {
                return Result<int>.Failure(Error.RateLimited(
                    CommentErrorCodes.RateLimitExceeded,
                    "Bạn bình luận quá nhanh. Vui lòng thử lại sau 1 phút."));
            }

            try
            {
                Comment reply = parent.Reply(userId.Value, body, _clock.UtcNow);
                _comments.Add(reply);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result<int>.Success(reply.Id);
            }
            catch (DomainException ex)
            {
                _rateLimiter.Release(rateKey);
                return Result<int>.Failure(DomainErrorMessages.ToError(ex));
            }
        }

        public async Task<Result> EditAsync(int commentId, string body, CancellationToken cancellationToken)
        {
            int? userId = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated || !userId.HasValue || userId.Value <= 0)
            {
                return Result.Failure(Error.Forbidden());
            }

            Comment comment = await _comments.GetByIdAsync(commentId, cancellationToken).ConfigureAwait(false);
            if (comment == null)
            {
                return Result.Failure(Error.NotFound("Comment"));
            }

            try
            {
                comment.Edit(userId.Value, body, _clock.UtcNow);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result.Success();
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }
        }

        public async Task<Result> DeleteAsync(int commentId, CancellationToken cancellationToken)
        {
            int? userId = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated || !userId.HasValue || userId.Value <= 0)
            {
                return Result.Failure(Error.Forbidden());
            }

            Comment comment = await _comments.GetByIdAsync(commentId, cancellationToken).ConfigureAwait(false);
            if (comment == null)
            {
                return Result.Failure(Error.NotFound("Comment"));
            }

            try
            {
                comment.Delete(userId.Value, _currentUser.IsAdmin);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result.Success();
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }
        }

        public static string BuildInitials(string userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                return "?";
            }

            string trimmed = userName.Trim();
            string[] parts = trimmed.Split(new[] { ' ', '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return (char.ToUpperInvariant(parts[0][0]).ToString() + char.ToUpperInvariant(parts[1][0]).ToString());
            }

            return trimmed.Length >= 2
                ? trimmed.Substring(0, 2).ToUpperInvariant()
                : trimmed.Substring(0, 1).ToUpperInvariant();
        }
    }
}
