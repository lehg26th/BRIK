using System;
using BRIK.Application.Leaderboard;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    public static class LeaderboardReadStoreServiceCollectionExtensions
    {
        public static IServiceCollection AddLeaderboardReadStore(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddScoped<ILeaderboardReadStore, EfLeaderboardReadStore>();
            return services;
        }
    }
}
