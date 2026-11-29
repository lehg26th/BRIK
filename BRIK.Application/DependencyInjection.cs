using System;
using BRIK.Application.Abstractions;
using BRIK.Application.Submissions.Events;
using BRIK.Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application
{
    /// <summary>Registers Application services. Called once from the composition root (web, JudgeWorker).</summary>
    public static class ApplicationServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            // Feature services (Account, Problems, Submissions, Comments): AddScoped when they are added.
            // Domain event handlers: AddTransient (stateless); their dependencies are resolved from the
            // current scope. Q-30: SubmissionJudgedEvent is only logged.
            services.AddTransient<IDomainEventHandler<SubmissionJudgedEvent>, SubmissionJudgedLogHandler>();

            return services;
        }
    }
}
