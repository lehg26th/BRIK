using System;
using System.Configuration;
using System.Web;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Leaderboard;
using BRIK.Application.Problems;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using BRIK.Infrastructure.Text;
using BRIK.Security;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK
{
    /// <summary>
    /// Composition root of the web application (DC-10). Builds the container once in
    /// Application_Start and opens one DI scope per HTTP request, so AppDbContext, the unit of work
    /// and the repositories are shared inside a request and disposed at EndRequest.
    /// Pages, user controls and master pages receive their services through the constructor
    /// (HttpRuntime.WebObjectActivator, .NET Framework 4.7.2+).
    /// </summary>
    /// <remarks>
    /// The web never registers the judge runner: user code is executed only by BRIK.JudgeWorker.
    /// </remarks>
    public static class DependencyConfig
    {
        internal const string ScopeKey = "__brik_di_scope";

        private static ServiceProvider _root;

        public static void Register()
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(GetConnectionString());
            services.AddProblemReadStore();   // IProblemReadStore (AsNoTracking projections, T19)
            services.AddProblemQueries();     // IProblemQueries + IProblemWorkspaceQueries + code templates (T19, T22)
            services.AddLeaderboardReadStore(); // ILeaderboardReadStore (F-34, GĐ-13)
            services.AddLeaderboardQueries();   // ILeaderboardQueries (F-34)
            services.AddMarkdownRendering();  // IMarkdownRenderer: Markdig + HtmlSanitizer, singleton
            services.AddScoped<ICurrentUser, HttpCurrentUser>();

            // ValidateScopes: resolving a scoped service (DbContext...) outside a request scope fails fast.
            _root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            HttpRuntime.WebObjectActivator = new ScopedWebObjectActivator(_root);
        }

        public static void BeginRequest(HttpContext context)
        {
            if (context == null || _root == null) return;
            context.Items[ScopeKey] = _root.CreateScope();
        }

        public static void EndRequest(HttpContext context)
        {
            if (context == null) return;

            var scope = context.Items[ScopeKey] as IServiceScope;
            if (scope == null) return;

            context.Items.Remove(ScopeKey);
            scope.Dispose();   // disposes AppDbContext and every other scoped IDisposable
        }

        internal static T Resolve<T>(HttpContext context) where T : class
        {
            if (context == null) return null;

            var scope = context.Items[ScopeKey] as IServiceScope;
            return scope != null ? scope.ServiceProvider.GetService<T>() : null;
        }

        public static void Shutdown()
        {
            var root = _root;
            _root = null;
            if (root != null) root.Dispose();
        }

        private static string GetConnectionString()
        {
            var setting = ConfigurationManager.ConnectionStrings[AppDbContext.DefaultConnectionName];
            if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
            {
                throw new ConfigurationErrorsException(
                    "Connection string '" + AppDbContext.DefaultConnectionName + "' is missing. "
                    + "Copy ConnectionStrings.example.config to ConnectionStrings.config and adjust it.");
            }

            return setting.ConnectionString;
        }
    }
}
