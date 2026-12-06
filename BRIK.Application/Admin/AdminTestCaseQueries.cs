using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read queries for viewing a problem's full test cases including hidden tests (F-19, BR-19).</summary>
    public sealed class AdminTestCaseQueries : IAdminTestCaseQueries
    {
        private readonly ICurrentUser _currentUser;
        private readonly IAdminTestCaseReadStore _readStore;

        public AdminTestCaseQueries(ICurrentUser currentUser, IAdminTestCaseReadStore readStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (readStore == null) throw new ArgumentNullException("readStore");

            _currentUser = currentUser;
            _readStore = readStore;
        }

        public async Task<Result<AdminProblemTestCasesDto>> GetByProblemIdAsync(int problemId, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<AdminProblemTestCasesDto>.Failure(auth.Error);
            }

            if (problemId <= 0)
            {
                return Result<AdminProblemTestCasesDto>.Failure(Error.NotFound("Problem"));
            }

            AdminProblemTestCasesDto dto =
                await _readStore.GetProblemTestCasesAsync(problemId, cancellationToken).ConfigureAwait(false);
            if (dto == null)
            {
                return Result<AdminProblemTestCasesDto>.Failure(Error.NotFound("Problem"));
            }

            return Result<AdminProblemTestCasesDto>.Success(dto);
        }
    }
}
