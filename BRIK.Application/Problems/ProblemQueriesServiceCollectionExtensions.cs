using System;
using BRIK.Application.Problems.Templates;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// DI registration for the problem read use cases: <see cref="IProblemQueries"/> (list/detail)
    /// and <see cref="IProblemWorkspaceQueries"/> (detail + starter code, UC-05).
    /// Requires an <see cref="IProblemReadStore"/> and an <see cref="Abstractions.ICurrentUser"/> registration.
    /// </summary>
    public static class ProblemQueriesServiceCollectionExtensions
    {
        public static IServiceCollection AddProblemQueries(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddCodeTemplates();
            services.AddScoped<IProblemQueries, ProblemQueries>();
            services.AddScoped<IProblemWorkspaceQueries, ProblemWorkspaceQueries>();
            return services;
        }
    }
}
