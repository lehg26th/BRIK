using System;
using BRIK.Application.Problems;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// Additive DI registration for <see cref="IProblemReadStore"/> without modifying existing DI files.
    /// </summary>
    public static class ProblemReadStoreServiceCollectionExtensions
    {
        public static IServiceCollection AddProblemReadStore(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddScoped<IProblemReadStore, ProblemReadStore>();
            return services;
        }
    }
}
