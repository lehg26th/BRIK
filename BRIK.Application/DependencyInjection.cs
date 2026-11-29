using System;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application
{
    /// <summary>Registers Application services. Called once from the composition root (web, JudgeWorker).</summary>
    public static class ApplicationServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            // Feature services (Account, Problems, Submissions, Comments) are registered here as Scoped
            // when they are added. Domain event handlers: services.AddScoped<IDomainEventHandler<TEvent>, Handler>().
            return services;
        }
    }
}
