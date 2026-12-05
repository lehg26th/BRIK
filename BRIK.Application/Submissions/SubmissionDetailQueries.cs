using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionDetailQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly ISubmissionRepository _submissions;

        public SubmissionDetailQueries(ICurrentUser currentUser, ISubmissionRepository submissions)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (submissions == null) throw new ArgumentNullException("submissions");

            _currentUser = currentUser;
            _submissions = submissions;
        }

        public async Task<Result<SubmissionDetailDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            if (id <= 0 || !_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));
            }

            Submission submission = await _submissions.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
            if (submission == null || !submission.IsOwnedBy(_currentUser.UserId.Value))
            {
                return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));
            }

            return Result<SubmissionDetailDto>.Success(new SubmissionDetailDto(
                submission.Id,
                submission.ProblemId,
                submission.Language,
                submission.Kind,
                submission.Status,
                submission.Verdict,
                submission.PassedTests,
                submission.TotalTests,
                submission.RuntimeMs,
                submission.CompileOutput,
                submission.SourceCode,
                submission.CreatedAt,
                submission.JudgedAt));
        }
    }
}
