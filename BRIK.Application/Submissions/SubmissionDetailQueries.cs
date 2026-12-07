using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionDetailQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly ISubmissionReadStore _readStore;

        public SubmissionDetailQueries(ICurrentUser currentUser, ISubmissionReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public Task<Result<SubmissionDetailDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return GetByIdAsync(id, true, cancellationToken);
        }

        /// <param name="includeSourceCode">
        /// Pass false when only the judging state is needed (e.g. the 2-second refresh timer),
        /// so the source code column is not read again.
        /// </param>
        public async Task<Result<SubmissionDetailDto>> GetByIdAsync(
            int id,
            bool includeSourceCode,
            CancellationToken cancellationToken)
        {
            if (id <= 0 || !_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));
            }

            SubmissionDetailDto detail = await _readStore
                .GetDetailByIdAsync(id, includeSourceCode, cancellationToken)
                .ConfigureAwait(false);
            if (detail == null || (!_currentUser.IsAdmin && detail.UserId != _currentUser.UserId.Value))
            {
                return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));
            }

            await AttachRuntimeComparisonAsync(detail, cancellationToken).ConfigureAwait(false);
            return Result<SubmissionDetailDto>.Success(detail);
        }

        private async Task AttachRuntimeComparisonAsync(SubmissionDetailDto detail, CancellationToken cancellationToken)
        {
            if (!RuntimePercentile.IsEligible(detail.Status, detail.Kind, detail.Verdict, detail.RuntimeMs))
            {
                return;
            }

            RuntimeRankCounts counts = await _readStore
                .CountAcceptedRuntimeRankAsync(
                    detail.Id,
                    detail.ProblemId,
                    detail.Language,
                    detail.RuntimeMs.Value,
                    cancellationToken)
                .ConfigureAwait(false) ?? RuntimeRankCounts.Empty;

            double? percent = RuntimePercentile.Compute(counts.SlowerCount, counts.OthersCount);
            detail.AttachRuntimeComparison(new RuntimeComparisonDto(counts.OthersCount, percent));
        }
    }
}
