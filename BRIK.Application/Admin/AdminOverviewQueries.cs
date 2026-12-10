using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public sealed class AdminOverviewQueries : IAdminOverviewQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly IAdminOverviewReadStore _readStore;

        public AdminOverviewQueries(ICurrentUser currentUser, IAdminOverviewReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public async Task<Result<AdminOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<AdminOverviewDto>.Failure(auth.Error);
            }

            AdminOverviewDto overview =
                await _readStore.GetOverviewAsync(cancellationToken).ConfigureAwait(false);
            return Result<AdminOverviewDto>.Success(overview);
        }
    }
}
