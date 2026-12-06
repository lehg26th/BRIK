using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read-side use case for dashboard overview metrics (/Admin/Default.aspx).</summary>
    public interface IAdminOverviewQueries
    {
        Task<Result<AdminOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken);
    }
}
