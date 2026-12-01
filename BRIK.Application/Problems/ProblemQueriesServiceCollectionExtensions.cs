using System;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Additive DI registration for <see cref="IProblemQueries"/> without modifying existing DI files.
    /// </summary>
    public static class ProblemQueriesServiceCollectionExtensions
    {
        public static IServiceCollection AddProblemQueries(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddScoped<IProblemQueries, ProblemQueries>();
            return services;
        }
    }
}
