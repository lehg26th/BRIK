using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Verifies <see cref="AdminAuthorization.RequireAdmin"/> before loading platform-wide
    /// submissions for /Admin/Submissions.aspx (F-43).
    /// </summary>
    public sealed class AdminSubmissionQueries : IAdminSubmissionQueries
    {
        public const int DefaultTake = 500;
        private const int MaxTake = 1000;

        private readonly ICurrentUser _currentUser;
        private readonly IAdminSubmissionReadStore _readStore;

        public AdminSubmissionQueries(ICurrentUser currentUser, IAdminSubmissionReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public async Task<Result<IReadOnlyList<AdminSubmissionListItemDto>>> GetSubmissionsAsync(
            int take,
            CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<IReadOnlyList<AdminSubmissionListItemDto>>.Failure(auth.Error);
            }

            int safeTake = take < 1 ? DefaultTake : Math.Min(take, MaxTake);
            IReadOnlyList<AdminSubmissionListItemDto> items = await _readStore
                .GetSubmissionsAsync(safeTake, cancellationToken)
                .ConfigureAwait(false);

            return Result<IReadOnlyList<AdminSubmissionListItemDto>>.Success(items);
        }
    }
}
