using System.Collections.Specialized;
using System.Linq;
using BRIK.Application.Judging;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Judging;
using BRIK.Infrastructure.Judging.Sandbox;
using BRIK.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Worker
{
    /// <summary>T29: worker-only registrations. Inspects descriptors so no database is needed.</summary>
    public class JudgeWorkerRegistrationTests
    {
        private const string Cs = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK_Unit_NeverCreated;Integrated Security=True";

        private static NameValueCollection DemoSettings(string pollMs = null)
        {
            var s = new NameValueCollection();
            s["Judge:AllowDemoMode"] = "true";
            if (pollMs != null) s["Judge:PollIntervalMs"] = pollMs;
            return s;
        }

        [Fact]
        public void AddJudging_IJudgeCapacity_IsTheSameInstanceAsSlotPool()
        {
            var services = new ServiceCollection().AddJudging(DemoSettings());
            using (var provider = services.BuildServiceProvider())
            {
                var capacity = provider.GetRequiredService<IJudgeCapacity>();
                Assert.Same(provider.GetRequiredService<SlotPool>(), capacity);
                Assert.Equal(capacity.SlotCount, capacity.HealthyCount);
            }
        }

        [Fact]
        public void AddJudging_IJudgeQueue_IsScopedAndImplementedByEfJudgeQueue()
        {
            var services = new ServiceCollection().AddJudging(DemoSettings());

            var d = Assert.Single(services, x => x.ServiceType == typeof(IJudgeQueue));
            Assert.Equal(ServiceLifetime.Scoped, d.Lifetime);
            Assert.Equal(typeof(EfJudgeQueue), d.ImplementationType);
        }

        [Fact]
        public void AddJudging_AppSettingsOverload_RegistersConfiguredWorkerOptions()
        {
            var services = new ServiceCollection().AddJudging(DemoSettings("250"));
            using (var provider = services.BuildServiceProvider())
            {
                Assert.Equal(250, provider.GetRequiredService<JudgeWorkerOptions>().PollIntervalMs);
            }
        }

        [Fact]
        public void AddJudging_InternalOverload_RegistersDefaultWorkerOptions()
        {
            var services = new ServiceCollection();
            services.AddJudging(new JudgeOptions(@"C:\brik-judge", 2, 20000, 200), null);
            using (var provider = services.BuildServiceProvider())
            {
                Assert.Equal(JudgeWorkerOptions.DefaultPollIntervalMs,
                             provider.GetRequiredService<JudgeWorkerOptions>().PollIntervalMs);
            }
        }

        [Fact]
        public void AddJudging_InternalOverload_DoesNotOverrideExistingWorkerOptions()
        {
            var services = new ServiceCollection();
            var custom = new JudgeWorkerOptions(500);
            services.AddSingleton(custom);
            services.AddJudging(new JudgeOptions(@"C:\brik-judge", 2, 20000, 200), null);
            using (var provider = services.BuildServiceProvider())
            {
                Assert.Same(custom, provider.GetRequiredService<JudgeWorkerOptions>());
            }
        }

        [Fact]
        public void AddInfrastructure_DoesNotRegisterIJudgeQueueOrCapacity_SoWebCannotClaim()
        {
            var services = new ServiceCollection().AddInfrastructure(Cs);

            Assert.DoesNotContain(services, x => x.ServiceType == typeof(IJudgeQueue));
            Assert.DoesNotContain(services, x => x.ServiceType == typeof(IJudgeCapacity));
        }
    }
}
