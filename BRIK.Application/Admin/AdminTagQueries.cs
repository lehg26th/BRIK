using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read queries for tag management (/Admin/Tags.aspx, F-41).</summary>
    public sealed class AdminTagQueries : IAdminTagQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly IAdminTagReadStore _readStore;

        public AdminTagQueries(ICurrentUser currentUser, IAdminTagReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public async Task<Result<IReadOnlyList<AdminTagListItemDto>>> GetTagsAsync(CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<IReadOnlyList<AdminTagListItemDto>>.Failure(auth.Error);
            }

            IReadOnlyList<AdminTagListItemDto> tags =
                await _readStore.GetTagsAsync(cancellationToken).ConfigureAwait(false);
            return Result<IReadOnlyList<AdminTagListItemDto>>.Success(tags);
        }
    }
}
