using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminOverviewQueries
    {
        Task<Result<AdminOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken);
    }
}
