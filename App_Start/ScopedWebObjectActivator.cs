using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Web;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK
{
    /// <summary>
    /// Plugged into <see cref="HttpRuntime.WebObjectActivator"/>: ASP.NET asks it to create pages,
    /// user controls, master pages, handlers, modules and many of its own internal types.
    /// Registered services come from the current request scope; types that declare a public
    /// constructor with parameters (e.g. a page that needs ICurrentUser) are built by constructor
    /// injection; everything else is created exactly as ASP.NET would without DI.
    /// </summary>
    internal sealed class ScopedWebObjectActivator : IServiceProvider
    {
        private const BindingFlags NonPublicCtorFlags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.CreateInstance;

        private readonly IServiceProvider _root;

        // Per type: true = constructor injection, false = plain Activator. Reflection runs once per type.
        private readonly ConcurrentDictionary<Type, bool> _needsInjection = new ConcurrentDictionary<Type, bool>();

        public ScopedWebObjectActivator(IServiceProvider root)
        {
            if (root == null) throw new ArgumentNullException("root");
            _root = root;
        }

        public object GetService(Type serviceType)
        {
            if (serviceType == null) throw new ArgumentNullException("serviceType");

            IServiceProvider provider = CurrentProvider();

            object registered = provider.GetService(serviceType);
            if (registered != null) return registered;

            if (_needsInjection.GetOrAdd(serviceType, NeedsInjection))
            {
                return ActivatorUtilities.CreateInstance(provider, serviceType);
            }

            // ASP.NET internal types may only have non-public constructors.
            return Activator.CreateInstance(serviceType, NonPublicCtorFlags, null, null, null);
        }

        private IServiceProvider CurrentProvider()
        {
            HttpContext context = HttpContext.Current;
            var scope = context != null ? context.Items[DependencyConfig.ScopeKey] as IServiceScope : null;
            return scope != null ? scope.ServiceProvider : _root;
        }

        private static bool NeedsInjection(Type type)
        {
            ConstructorInfo[] ctors = type.GetConstructors();
            bool hasParameterless = ctors.Any(c => c.GetParameters().Length == 0);
            bool hasParameterized = ctors.Any(c => c.GetParameters().Length > 0);
            return hasParameterized && !hasParameterless;
        }
    }
}
