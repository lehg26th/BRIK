using System;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Additive DI registration for <see cref="ILeaderboardQueries"/>.
    /// Requires <see cref="ILeaderboardReadStore"/> and <see cref="Abstractions.ICurrentUser"/>.
    /// </summary>
    public static class LeaderboardQueriesServiceCollectionExtensions
    {
        public static IServiceCollection AddLeaderboardQueries(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddScoped<ILeaderboardQueries, LeaderboardQueries>();
            return services;
        }
    }
}
