using System;
using BRIK.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Infrastructure.Text
{
    /// <summary>Registers <see cref="IMarkdownRenderer"/> for the web (problem statements). The JudgeWorker does not need it.</summary>
    public static class MarkdownRenderingServiceCollectionExtensions
    {
        public static IServiceCollection AddMarkdownRendering(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            // Stateless after construction and thread-safe (see MarkdigMarkdownRenderer remarks).
            services.AddSingleton<IMarkdownRenderer, MarkdigMarkdownRenderer>();
            return services;
        }
    }
}
