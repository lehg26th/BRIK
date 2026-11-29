using System;
using System.Collections.Concurrent;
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
    internal sealed class DomainEventDispatcher : IDomainEventDispatcher
    {
        private static readonly MethodInfo DispatchOneDefinition =
            typeof(DomainEventDispatcher).GetMethod("DispatchOneAsync", BindingFlags.NonPublic | BindingFlags.Static);

        private static readonly ConcurrentDictionary<Type, Func<IServiceProvider, IDomainEvent, CancellationToken, Task>> Invokers =
            new ConcurrentDictionary<Type, Func<IServiceProvider, IDomainEvent, CancellationToken, Task>>();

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
                var invoke = Invokers.GetOrAdd(domainEvent.GetType(), CreateInvoker);
                await invoke(_serviceProvider, domainEvent, cancellationToken);
            }
        }

        /// <summary>Builds a typed delegate once per event type (no 'dynamic', no Microsoft.CSharp).</summary>
        private static Func<IServiceProvider, IDomainEvent, CancellationToken, Task> CreateInvoker(Type eventType)
        {
            var method = DispatchOneDefinition.MakeGenericMethod(eventType);
            return (Func<IServiceProvider, IDomainEvent, CancellationToken, Task>)Delegate.CreateDelegate(
                typeof(Func<IServiceProvider, IDomainEvent, CancellationToken, Task>), method);
        }

        private static async Task DispatchOneAsync<TEvent>(IServiceProvider serviceProvider, IDomainEvent domainEvent,
                                                           CancellationToken cancellationToken)
            where TEvent : IDomainEvent
        {
            var typedEvent = (TEvent)domainEvent;
            foreach (var handler in serviceProvider.GetServices<IDomainEventHandler<TEvent>>())
            {
                await handler.HandleAsync(typedEvent, cancellationToken);
            }
        }
    }
}
