using System;
using BRIK.Application.Problems.Signatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Registers <see cref="IJudgeProgramBuilder"/> and its language drivers. Called by the JudgeWorker
    /// composition root only (the web needs starter code, not drivers). Pure code generation: nothing here runs code.
    /// </summary>
    public static class JudgeProgramServiceCollectionExtensions
    {
        public static IServiceCollection AddJudgePrograms(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.TryAddSingleton<FunctionSignatureParser>();
            services.AddSingleton<IJudgeDriverStrategy, PythonJudgeDriverStrategy>();
            services.AddSingleton<IJudgeDriverStrategy, CSharpJudgeDriverStrategy>();
            services.AddSingleton<IJudgeDriverStrategy, CppJudgeDriverStrategy>();
            services.AddSingleton<IJudgeProgramBuilder, JudgeProgramBuilder>();

            return services;
        }
    }
}
