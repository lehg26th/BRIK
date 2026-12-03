using System;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Problems;
using BRIK.Domain.Interfaces;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure
{
    public class ProblemQueriesCompositionTests
    {
        private const string Cs = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK_Unit_NeverCreated;Integrated Security=True";

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return false; } }
            public int? UserId { get { return null; } }
            public string UserName { get { return null; } }
            public bool IsAdmin { get { return false; } }
        }

        private sealed class FakeProblemsListPage
        {
            public FakeProblemsListPage(IProblemQueries problems, ICurrentUser currentUser, ITagRepository tags)
            {
                Problems = problems;
                CurrentUser = currentUser;
                Tags = tags;
            }

            public IProblemQueries Problems { get; private set; }
            public ICurrentUser CurrentUser { get; private set; }
            public ITagRepository Tags { get; private set; }
        }

        private sealed class CompositeServiceProvider : IServiceProvider
        {
            private readonly IServiceProvider _subScope;
            private readonly IServiceProvider _outerScope;

            public CompositeServiceProvider(IServiceProvider subScope, IServiceProvider outerScope)
            {
                _subScope = subScope;
                _outerScope = outerScope;
            }

            public object GetService(Type serviceType)
            {
                if (serviceType == typeof(IProblemQueries) || serviceType == typeof(IProblemReadStore))
                {
                    return _subScope.GetService(serviceType);
                }

                return _outerScope.GetService(serviceType);
            }
        }

        private static ServiceProvider BuildOuterProvider()
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(Cs);
            services.AddScoped<ICurrentUser, StubCurrentUser>();
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static ServiceProvider BuildProblemSubProvider(Func<AppDbContext> dbFactory, Func<ICurrentUser> userFactory)
        {
            var services = new ServiceCollection();
            services.AddScoped(_ => dbFactory());
            services.AddScoped(_ => userFactory());
            services.AddProblemReadStore();
            services.AddProblemQueries();
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        [Fact]
        public void AdditiveRegistration_ResolvesProblemsPageDependencies_InsideRequestSubScope()
        {
            using (var outerRoot = BuildOuterProvider())
            using (var outerScope = outerRoot.CreateScope())
            using (var subRoot = BuildProblemSubProvider(
                () => outerScope.ServiceProvider.GetRequiredService<AppDbContext>(),
                () => outerScope.ServiceProvider.GetRequiredService<ICurrentUser>()))
            using (var subScope = subRoot.CreateScope())
            {
                var composite = new CompositeServiceProvider(subScope.ServiceProvider, outerScope.ServiceProvider);
                var page = ActivatorUtilities.CreateInstance<FakeProblemsListPage>(composite);

                Assert.NotNull(page.Problems);
                Assert.NotNull(page.CurrentUser);
                Assert.NotNull(page.Tags);
                Assert.False(page.CurrentUser.IsAuthenticated);
            }
        }

        [Fact]
        public void AdditiveRegistration_ProblemQueriesCannotBeResolvedFromRoot()
        {
            using (var outerRoot = BuildOuterProvider())
            using (var subRoot = BuildProblemSubProvider(
                () => outerRoot.GetRequiredService<AppDbContext>(),
                () => outerRoot.GetRequiredService<ICurrentUser>()))
            {
                Assert.Throws<InvalidOperationException>(() => subRoot.GetRequiredService<IProblemQueries>());
                Assert.Throws<InvalidOperationException>(() => subRoot.GetRequiredService<IProblemReadStore>());
            }
        }

        [Fact]
        public void AdditiveRegistration_DifferentScopesProduceDistinctInstances()
        {
            using (var outerRoot = BuildOuterProvider())
            {
                IServiceScope currentOuter = null;
                using (var subRoot = BuildProblemSubProvider(
                    () => currentOuter.ServiceProvider.GetRequiredService<AppDbContext>(),
                    () => currentOuter.ServiceProvider.GetRequiredService<ICurrentUser>()))
                {
                    IProblemQueries q1, q2, q3;
                    using (currentOuter = outerRoot.CreateScope())
                    using (var s1 = subRoot.CreateScope())
                    {
                        q1 = s1.ServiceProvider.GetRequiredService<IProblemQueries>();
                        q2 = s1.ServiceProvider.GetRequiredService<IProblemQueries>();
                    }

                    using (currentOuter = outerRoot.CreateScope())
                    using (var s2 = subRoot.CreateScope())
                    {
                        q3 = s2.ServiceProvider.GetRequiredService<IProblemQueries>();
                    }

                    Assert.Same(q1, q2);
                    Assert.NotSame(q1, q3);
                }
            }
        }
    }
}
