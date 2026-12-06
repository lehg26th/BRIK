using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read queries for user management (/Admin/Users.aspx, F-42).</summary>
    public sealed class AdminUserQueries : IAdminUserQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly IAdminUserReadStore _readStore;

        public AdminUserQueries(ICurrentUser currentUser, IAdminUserReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public async Task<Result<IReadOnlyList<AdminUserListItemDto>>> GetUsersAsync(CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<IReadOnlyList<AdminUserListItemDto>>.Failure(auth.Error);
            }

            IReadOnlyList<AdminUserListItemDto> users =
                await _readStore.GetUsersAsync(cancellationToken).ConfigureAwait(false);
            return Result<IReadOnlyList<AdminUserListItemDto>>.Success(users);
        }
    }
}
