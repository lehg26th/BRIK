using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Infrastructure.Events
{
    /// <summary>
    /// Resolves every IDomainEventHandler&lt;TEvent&gt; for the runtime type of each event from the
    /// current DI scope and awaits them one by one (same DbContext: never run them in parallel).
    /// No handler registered → the event is simply ignored.
    /// </summary>
    /// <remarks>
    /// Events arrive as IDomainEvent, but handlers are registered per concrete type. One reflection call
    /// (MakeGenericMethod) bridges the two; no 'dynamic' (would need Microsoft.CSharp) and no cache
    /// (a few events per request, so the reflection cost does not matter).
    /// </remarks>
    
    internal sealed class DomainEventDispatcher : IDomainEventDispatcher
    {
        private static readonly MethodInfo DispatchOneDefinition =
            typeof(DomainEventDispatcher).GetMethod(nameof(DispatchOneAsync), BindingFlags.NonPublic | BindingFlags.Static);

        private readonly IServiceProvider _serviceProvider;

        public DomainEventDispatcher(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null) throw new ArgumentNullException("serviceProvider");
            _serviceProvider = serviceProvider;
        }

        public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
        {
            if (domainEvents == null) throw new ArgumentNullException("domainEvents");

            foreach (var domainEvent in domainEvents)
            {
                if (domainEvent == null) continue;

                var method = DispatchOneDefinition.MakeGenericMethod(domainEvent.GetType());
                var task = (Task)method.Invoke(null, new object[] { _serviceProvider, domainEvent, cancellationToken });
                await task;
            }
        }

        private static async Task DispatchOneAsync<TEvent>(IServiceProvider serviceProvider, TEvent domainEvent,
                                                           CancellationToken cancellationToken)
            where TEvent : IDomainEvent
        {
            foreach (var handler in serviceProvider.GetServices<IDomainEventHandler<TEvent>>())
            {
                await handler.HandleAsync(domainEvent, cancellationToken);
            }
        }
    }
}
