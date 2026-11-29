using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Domain.Common;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Events
{
    public class DomainEventDispatcherTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private sealed class OtherEvent : IDomainEvent
        {
            public DateTime OccurredAt { get { return Now; } }
        }

        private sealed class JudgedHandler : IDomainEventHandler<SubmissionJudgedEvent>
        {
            private readonly string _name;
            private readonly List<string> _log;
            public JudgedHandler(string name, List<string> log) { _name = name; _log = log; }

            public async Task HandleAsync(SubmissionJudgedEvent e, CancellationToken ct)
            {
                _log.Add(_name + ":start:" + e.SubmissionId);
                await Task.Delay(20);
                _log.Add(_name + ":end:" + e.SubmissionId);
            }
        }

        private sealed class OtherHandler : IDomainEventHandler<OtherEvent>
        {
            private readonly List<string> _log;
            public OtherHandler(List<string> log) { _log = log; }
            public Task HandleAsync(OtherEvent e, CancellationToken ct) { _log.Add("other"); return Task.FromResult(0); }
        }

        private static SubmissionJudgedEvent Judged(int id)
        {
            return new SubmissionJudgedEvent(id, 1, 2, Verdict.Accepted, Now);
        }

        private static IDomainEventDispatcher Build(List<string> log, Action<IServiceCollection> configure)
        {
            var services = new ServiceCollection();
            configure(services);
            services.AddScoped<IDomainEventDispatcher>(sp => CreateDispatcher(sp));
            var provider = services.BuildServiceProvider();
            return provider.CreateScope().ServiceProvider.GetRequiredService<IDomainEventDispatcher>();
        }

        private static IDomainEventDispatcher CreateDispatcher(IServiceProvider sp)
        {
            var type = typeof(BRIK.Infrastructure.InfrastructureServiceCollectionExtensions).Assembly
                .GetType("BRIK.Infrastructure.Events.DomainEventDispatcher", true);
            return (IDomainEventDispatcher)Activator.CreateInstance(type, sp);
        }

        [Fact]
        public async Task Dispatch_CallsHandlerOfMatchingTypeOnly()
        {
            var log = new List<string>();
            var d = Build(log, s =>
            {
                s.AddScoped<IDomainEventHandler<SubmissionJudgedEvent>>(_ => new JudgedHandler("a", log));
                s.AddScoped<IDomainEventHandler<OtherEvent>>(_ => new OtherHandler(log));
            });

            await d.DispatchAsync(new IDomainEvent[] { Judged(7) }, CancellationToken.None);

            Assert.Equal(new[] { "a:start:7", "a:end:7" }, log);
        }

        [Fact]
        public async Task Dispatch_MultipleHandlers_RunSequentially()
        {
            var log = new List<string>();
            var d = Build(log, s =>
            {
                s.AddScoped<IDomainEventHandler<SubmissionJudgedEvent>>(_ => new JudgedHandler("a", log));
                s.AddScoped<IDomainEventHandler<SubmissionJudgedEvent>>(_ => new JudgedHandler("b", log));
            });

            await d.DispatchAsync(new IDomainEvent[] { Judged(1) }, CancellationToken.None);

            Assert.Equal(new[] { "a:start:1", "a:end:1", "b:start:1", "b:end:1" }, log);
        }

        [Fact]
        public async Task Dispatch_MultipleEvents_InOrder()
        {
            var log = new List<string>();
            var d = Build(log, s => s.AddScoped<IDomainEventHandler<SubmissionJudgedEvent>>(_ => new JudgedHandler("a", log)));

            await d.DispatchAsync(new IDomainEvent[] { Judged(1), Judged(2) }, CancellationToken.None);

            Assert.Equal(new[] { "a:start:1", "a:end:1", "a:start:2", "a:end:2" }, log);
        }

        [Fact]
        public async Task Dispatch_NoHandlerRegistered_DoesNotThrow()
        {
            var d = Build(new List<string>(), s => { });
            await d.DispatchAsync(new IDomainEvent[] { Judged(1), new OtherEvent() }, CancellationToken.None);
        }

        [Fact]
        public async Task Dispatch_EmptyList_DoesNothing()
        {
            var d = Build(new List<string>(), s => { });
            await d.DispatchAsync(new IDomainEvent[0], CancellationToken.None);
        }

        [Fact]
        public async Task Dispatch_NullEntryIsSkipped()
        {
            var log = new List<string>();
            var d = Build(log, s => s.AddScoped<IDomainEventHandler<SubmissionJudgedEvent>>(_ => new JudgedHandler("a", log)));
            await d.DispatchAsync(new IDomainEvent[] { null, Judged(3) }, CancellationToken.None);
            Assert.Equal(2, log.Count);
        }

        [Fact]
        public async Task Dispatch_NullCollection_Throws()
        {
            var d = Build(new List<string>(), s => { });
            await Assert.ThrowsAsync<ArgumentNullException>(() => d.DispatchAsync(null, CancellationToken.None));
        }

        [Fact]
        public async Task Dispatch_HandlerFailure_Propagates()
        {
            var d = Build(new List<string>(), s => s.AddScoped<IDomainEventHandler<OtherEvent>>(_ => new ThrowingHandler()));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => d.DispatchAsync(new IDomainEvent[] { new OtherEvent() }, CancellationToken.None));
        }

        private sealed class ThrowingHandler : IDomainEventHandler<OtherEvent>
        {
            public Task HandleAsync(OtherEvent e, CancellationToken ct) { throw new InvalidOperationException("boom"); }
        }
    }
}
