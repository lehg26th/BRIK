using System;
using BRIK.Application.Problems.Signatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BRIK.Application.Problems.Templates
{
    /// <summary>
    /// DI registration for <see cref="ICodeTemplateGenerator"/> and its language strategies (F-14).
    /// Idempotent: calling it more than once registers nothing twice.
    /// </summary>
    public static class CodeTemplateServiceCollectionExtensions
    {
        public static IServiceCollection AddCodeTemplates(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.TryAddSingleton<FunctionSignatureParser>();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILanguageCodeTemplateStrategy, CSharpCodeTemplateStrategy>());
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILanguageCodeTemplateStrategy, PythonCodeTemplateStrategy>());
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILanguageCodeTemplateStrategy, CppCodeTemplateStrategy>());
            services.TryAddSingleton<ICodeTemplateGenerator, CodeTemplateGenerator>();

            return services;
        }
    }
}
