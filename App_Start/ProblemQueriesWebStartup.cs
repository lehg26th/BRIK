using System;
using System.Web;
using BRIK.Application.Abstractions;
using BRIK.Application.Problems;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using Microsoft.Extensions.DependencyInjection;

[assembly: PreApplicationStartMethod(typeof(BRIK.App_Start.ProblemQueriesWebStartup), "Initialize")]

namespace BRIK.App_Start
{
    /// <summary>
    /// Registers <see cref="IProblemReadStore"/> and <see cref="IProblemQueries"/> additively
    /// without modifying existing composition files (<see cref="DependencyConfig"/> or Global.asax).
    /// </summary>
    public static class ProblemQueriesWebStartup
    {
        private static int _initialized;

        public static void Initialize()
        {
            if (System.Threading.Interlocked.Exchange(ref _initialized, 1) == 1)
            {
                return;
            }

            HttpApplication.RegisterModule(typeof(ProblemQueriesActivatorModule));
        }

        internal sealed class ProblemQueriesActivatorModule : IHttpModule
        {
            internal const string SubScopeKey = "__brik_problem_queries_scope";
            private static readonly object ActivatorLock = new object();

            public void Init(HttpApplication context)
            {
                if (context == null) return;

                context.BeginRequest += OnBeginRequest;
                context.EndRequest += OnEndRequest;
            }

            public void Dispose()
            {
            }

            private static void OnBeginRequest(object sender, EventArgs e)
            {
                EnsureActivatorWrapped();
            }

            private static void OnEndRequest(object sender, EventArgs e)
            {
                var app = sender as HttpApplication;
                var ctx = app != null ? app.Context : HttpContext.Current;
                if (ctx == null) return;

                var scope = ctx.Items[SubScopeKey] as IServiceScope;
                if (scope == null) return;

                ctx.Items.Remove(SubScopeKey);
                scope.Dispose();
            }

            private static void EnsureActivatorWrapped()
            {
                if (HttpRuntime.WebObjectActivator is ProblemQueriesWebObjectActivator)
                {
                    return;
                }

                lock (ActivatorLock)
                {
                    if (HttpRuntime.WebObjectActivator is ProblemQueriesWebObjectActivator)
                    {
                        return;
                    }

                    var inner = HttpRuntime.WebObjectActivator;
                    if (inner == null)
                    {
                        return;
                    }

                    HttpRuntime.WebObjectActivator = new ProblemQueriesWebObjectActivator(inner);
                }
            }
        }

        internal sealed class ProblemQueriesWebObjectActivator : IServiceProvider
        {
            private readonly IServiceProvider _inner;
            private readonly ServiceProvider _problemProvider;

            public ProblemQueriesWebObjectActivator(IServiceProvider inner)
            {
                if (inner == null) throw new ArgumentNullException("inner");

                _inner = inner;

                var services = new ServiceCollection();
                services.AddScoped(_ => ResolveFromInner<AppDbContext>());
                services.AddScoped(_ => ResolveFromInner<ICurrentUser>());
                services.AddProblemReadStore();
                services.AddProblemQueries();

                _problemProvider = services.BuildServiceProvider(
                    new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            }

            public object GetService(Type serviceType)
            {
                if (serviceType == null) throw new ArgumentNullException("serviceType");

                if (serviceType == typeof(IProblemQueries) || serviceType == typeof(IProblemReadStore))
                {
                    return ResolveFromSubScope(serviceType);
                }

                if (typeof(BRIK.Problems.Default).IsAssignableFrom(serviceType))
                {
                    var composite = new CompositeServiceProvider(this, _inner);
                    return ActivatorUtilities.CreateInstance(composite, serviceType);
                }

                return _inner.GetService(serviceType);
            }

            private T ResolveFromInner<T>() where T : class
            {
                return (T)_inner.GetService(typeof(T));
            }

            private object ResolveFromSubScope(Type serviceType)
            {
                var ctx = HttpContext.Current;
                if (ctx == null)
                {
                    return null;
                }

                var scope = ctx.Items[ProblemQueriesActivatorModule.SubScopeKey] as IServiceScope;
                if (scope == null)
                {
                    scope = _problemProvider.CreateScope();
                    ctx.Items[ProblemQueriesActivatorModule.SubScopeKey] = scope;
                }

                return scope.ServiceProvider.GetService(serviceType);
            }

            private sealed class CompositeServiceProvider : IServiceProvider
            {
                private readonly ProblemQueriesWebObjectActivator _owner;
                private readonly IServiceProvider _inner;

                public CompositeServiceProvider(ProblemQueriesWebObjectActivator owner, IServiceProvider inner)
                {
                    _owner = owner;
                    _inner = inner;
                }

                public object GetService(Type serviceType)
                {
                    if (serviceType == typeof(IProblemQueries) || serviceType == typeof(IProblemReadStore))
                    {
                        return _owner.ResolveFromSubScope(serviceType);
                    }

                    return _inner.GetService(serviceType);
                }
            }
        }
    }
}
