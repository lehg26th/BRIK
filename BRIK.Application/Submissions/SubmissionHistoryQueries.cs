using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionHistoryQueries
    {
        public const int DefaultTake = 100;
        private const int MaxTake = 200;

        private readonly ICurrentUser _currentUser;
        private readonly ISubmissionReadStore _readStore;

        public SubmissionHistoryQueries(ICurrentUser currentUser, ISubmissionReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public async Task<Result<SubmissionHistoryDto>> GetMineAsync(int take, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result<SubmissionHistoryDto>.Failure(Error.Forbidden());
            }

            int safeTake = take < 1 ? DefaultTake : Math.Min(take, MaxTake);
            IReadOnlyList<UserSubmissionItemDto> items = await _readStore
                .GetUserSubmissionsAsync(_currentUser.UserId.Value, safeTake, cancellationToken)
                .ConfigureAwait(false);

            return Result<SubmissionHistoryDto>.Success(new SubmissionHistoryDto(items));
        }
    }
}
