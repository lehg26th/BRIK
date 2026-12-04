using System;
using BRIK.Application.Problems.Signatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Registers <see cref="IJudgeService"/> (Scoped: one per judge job, like its repositories/unit of work).
    /// Called by the JudgeWorker composition root only, never by the web. The worker must also call
    /// <see cref="JudgeProgramServiceCollectionExtensions.AddJudgePrograms"/> and register an
    /// <see cref="ICodeRunner"/> (Infrastructure).
    /// </summary>
    public static class JudgeServiceCollectionExtensions
    {
        public static IServiceCollection AddJudgeService(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.TryAddSingleton<FunctionSignatureParser>();
            services.TryAddScoped<IJudgeService, JudgeService>();
            return services;
        }
    }
}
