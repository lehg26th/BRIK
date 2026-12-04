using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionService : ISubmissionService
    {
        public const int MaxSubmissionsPerMinute = 5;
        public static readonly TimeSpan SubmissionWindow = TimeSpan.FromMinutes(1);

        private readonly ICurrentUser _currentUser;
        private readonly IProblemRepository _problems;
        private readonly ISubmissionRepository _submissions;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public SubmissionService(
            ICurrentUser currentUser,
            IProblemRepository problems,
            ISubmissionRepository submissions,
            IUnitOfWork unitOfWork,
            IClock clock)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (problems == null) throw new ArgumentNullException("problems");
            if (submissions == null) throw new ArgumentNullException("submissions");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _currentUser = currentUser;
            _problems = problems;
            _submissions = submissions;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public Task<Result<SubmissionPendingDto>> RunAsync(SubmissionRequest request, CancellationToken cancellationToken)
        {
            return CreatePendingAsync(request, SubmissionKind.Run, cancellationToken);
        }

        public Task<Result<SubmissionPendingDto>> SubmitAsync(SubmissionRequest request, CancellationToken cancellationToken)
        {
            return CreatePendingAsync(request, SubmissionKind.Submit, cancellationToken);
        }

        private async Task<Result<SubmissionPendingDto>> CreatePendingAsync(
            SubmissionRequest request,
            SubmissionKind kind,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                return Result<SubmissionPendingDto>.Failure(Error.Validation(
                    SubmissionErrorCodes.RequestRequired,
                    "Thông tin nộp bài là bắt buộc."));
            }

            int? userId = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated || !userId.HasValue || userId.Value <= 0)
            {
                return Result<SubmissionPendingDto>.Failure(Error.Forbidden());
            }

            if (!await _problems.IsPublishedAsync(request.ProblemId, cancellationToken).ConfigureAwait(false))
            {
                return Result<SubmissionPendingDto>.Failure(Error.NotFound("Problem"));
            }

            DateTime now = _clock.UtcNow;
            DateTime since = now - SubmissionWindow;
            int recentCount = await _submissions.CountSinceAsync(userId.Value, since, cancellationToken)
                .ConfigureAwait(false);
            if (recentCount >= MaxSubmissionsPerMinute)
            {
                return Result<SubmissionPendingDto>.Failure(Error.RateLimited(
                    SubmissionErrorCodes.RateLimitExceeded,
                    "Bạn chỉ được nộp hoặc chạy thử tối đa 5 lần trong mỗi phút."));
            }

            Submission submission;
            try
            {
                submission = Submission.Create(
                    userId.Value,
                    request.ProblemId,
                    request.Language,
                    kind,
                    request.SourceCode,
                    now);
            }
            catch (DomainException ex)
            {
                return Result<SubmissionPendingDto>.Failure(Error.Validation(ex.Code, ex.Message));
            }

            _submissions.Add(submission);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Result<SubmissionPendingDto>.Success(new SubmissionPendingDto(
                submission.Id,
                submission.ProblemId,
                submission.Kind,
                submission.Status,
                submission.CreatedAt));
        }
    }
}
