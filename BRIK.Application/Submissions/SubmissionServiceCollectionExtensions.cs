using System;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application.Submissions
{
    public static class SubmissionServiceCollectionExtensions
    {
        public static IServiceCollection AddSubmissionService(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddScoped<ISubmissionService, SubmissionService>();
            return services;
        }
    }
}
