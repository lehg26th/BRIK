using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    public interface IAdminOverviewReadStore
    {
        Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken);
    }
}
