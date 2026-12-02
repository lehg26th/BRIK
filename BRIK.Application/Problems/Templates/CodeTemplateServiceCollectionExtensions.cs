using System;
using BRIK.Application.Problems.Signatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BRIK.Application.Problems.Templates
{
    /// <summary>
    /// Additive DI registration for <see cref="ICodeTemplateGenerator"/> and its language strategies
    /// without modifying existing DI files.
    /// </summary>
    public static class CodeTemplateServiceCollectionExtensions
    {
        public static IServiceCollection AddCodeTemplates(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.TryAddSingleton<FunctionSignatureParser>();
            services.AddSingleton<ILanguageCodeTemplateStrategy, CSharpCodeTemplateStrategy>();
            services.AddSingleton<ILanguageCodeTemplateStrategy, PythonCodeTemplateStrategy>();
            services.AddSingleton<ILanguageCodeTemplateStrategy, CppCodeTemplateStrategy>();
            services.AddSingleton<ICodeTemplateGenerator, CodeTemplateGenerator>();

            return services;
        }
    }
}
