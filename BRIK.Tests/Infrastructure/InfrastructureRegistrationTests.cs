using System;
using BRIK.Application.Abstractions;
using BRIK.Domain.Repositories;
using BRIK.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure
{
    public class InfrastructureRegistrationTests
    {
        private const string Cs = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK_Unit_NeverCreated;Integrated Security=True";

        private static ServiceProvider Build()
        {
            var services = new ServiceCollection();
            services.AddInfrastructure(Cs);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        [Fact]
        public void AddInfrastructure_ResolvesAllServicesInScope()
        {
            using (var provider = Build())
            using (var scope = provider.CreateScope())
            {
                var sp = scope.ServiceProvider;
                Assert.NotNull(sp.GetRequiredService<IUnitOfWork>());
                Assert.NotNull(sp.GetRequiredService<IDomainEventDispatcher>());
                Assert.NotNull(sp.GetRequiredService<IUserRepository>());
                Assert.NotNull(sp.GetRequiredService<IProblemRepository>());
                Assert.NotNull(sp.GetRequiredService<ITagRepository>());
                Assert.NotNull(sp.GetRequiredService<ISubmissionRepository>());
                Assert.NotNull(sp.GetRequiredService<ICommentRepository>());
                Assert.NotNull(sp.GetRequiredService<IClock>());
            }
        }

        [Fact]
        public void IClock_IsSingleton_AndReturnsUtc()
        {
            using (var provider = Build())
            {
                IClock a, b;
                using (var s1 = provider.CreateScope()) a = s1.ServiceProvider.GetRequiredService<IClock>();
                using (var s2 = provider.CreateScope()) b = s2.ServiceProvider.GetRequiredService<IClock>();
                Assert.Same(a, b);
                Assert.Equal(DateTimeKind.Utc, a.UtcNow.Kind);
                Assert.InRange(a.UtcNow, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
            }
        }

        [Fact]
        public void Repositories_AreScoped()
        {
            using (var provider = Build())
            {
                IProblemRepository r1, r2, r3;
                using (var s1 = provider.CreateScope())
                {
                    r1 = s1.ServiceProvider.GetRequiredService<IProblemRepository>();
                    r2 = s1.ServiceProvider.GetRequiredService<IProblemRepository>();
                }
                using (var s2 = provider.CreateScope())
                    r3 = s2.ServiceProvider.GetRequiredService<IProblemRepository>();

                Assert.Same(r1, r2);
                Assert.NotSame(r1, r3);
            }
        }

        [Fact]
        public void RepositoryCannotBeResolvedFromRoot_WhenScopesValidated()
        {
            using (var provider = Build())
            {
                Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IUserRepository>());
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void AddInfrastructure_BlankConnectionString_Throws(string cs)
        {
            Assert.Throws<ArgumentException>(() => new ServiceCollection().AddInfrastructure(cs));
        }

        [Fact]
        public void AddInfrastructure_NullServices_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => InfrastructureServiceCollectionExtensions.AddInfrastructure(null, Cs));
        }
    }
}
