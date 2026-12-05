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

        public async Task<Result<SubmissionDetailDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            if (id <= 0 || !_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));
            }

            SubmissionDetailDto detail = await _readStore.GetDetailByIdAsync(id, cancellationToken).ConfigureAwait(false);
            if (detail == null || (!_currentUser.IsAdmin && detail.UserId != _currentUser.UserId.Value))
            {
                return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));
            }

            return Result<SubmissionDetailDto>.Success(detail);
        }
    }
}
