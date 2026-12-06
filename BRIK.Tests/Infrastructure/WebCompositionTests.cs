using System;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Admin;
using BRIK.Application.Statistics;
using BRIK.Application.Submissions;
using BRIK.Domain.Interfaces;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure
{
    /// <summary>
    /// Mirrors the composition done by the web DependencyConfig.Register (T08): AddApplication +
    /// AddInfrastructure + a scoped ICurrentUser, built with ValidateScopes/ValidateOnBuild.
    /// The web classes themselves (DependencyConfig, ScopedWebObjectActivator, HttpCurrentUser)
    /// are covered by docs/testing/manual-checklist-t08-di-detail.md. No DB connection is opened.
    /// </summary>
    public class WebCompositionTests
    {
        private const string Cs = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK_Unit_NeverCreated;Integrated Security=True";

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return false; } }
            public int? UserId { get { return null; } }
            public string UserName { get { return null; } }
            public bool IsAdmin { get { return false; } }
        }

        /// <summary>Stand-in for a page that receives ICurrentUser through its constructor.</summary>
        private sealed class FakePage
        {
            public FakePage(ICurrentUser user, IUnitOfWork uow)
            {
                User = user;
                Uow = uow;
            }

            public ICurrentUser User { get; private set; }
            public IUnitOfWork Uow { get; private set; }
        }

        private static ServiceProvider Build()
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(Cs);
            services.AddScoped<ICurrentUser, StubCurrentUser>();
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        [Fact]
        public void Build_WithValidateOnBuild_HasNoCaptiveDependencies()
        {
            using (var provider = Build())
            {
                Assert.NotNull(provider);
            }
        }

        [Fact]
        public void Scope_ResolvesEverythingPagesNeed()
        {
            using (var provider = Build())
            using (var scope = provider.CreateScope())
            {
                var sp = scope.ServiceProvider;
                Assert.NotNull(sp.GetRequiredService<ICurrentUser>());
                Assert.NotNull(sp.GetRequiredService<IUnitOfWork>());
                Assert.NotNull(sp.GetRequiredService<IUserRepository>());
                Assert.NotNull(sp.GetRequiredService<IProblemRepository>());
                Assert.NotNull(sp.GetRequiredService<ITagRepository>());
                Assert.NotNull(sp.GetRequiredService<ISubmissionRepository>());
                Assert.NotNull(sp.GetRequiredService<ICommentRepository>());
                Assert.NotNull(sp.GetRequiredService<IStatsService>());
                Assert.NotNull(sp.GetRequiredService<IStatsReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAccountProfileService>());
                Assert.NotNull(sp.GetRequiredService<IAccountProfileReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAdminAccessService>());
                Assert.NotNull(sp.GetRequiredService<IAdminProblemReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAdminProblemQueries>());
                Assert.NotNull(sp.GetRequiredService<IAdminProblemService>());
                Assert.NotNull(sp.GetRequiredService<IAdminSubmissionReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAdminSubmissionQueries>());
                Assert.NotNull(sp.GetRequiredService<IAdminTestCaseReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAdminTestCaseQueries>());
                Assert.NotNull(sp.GetRequiredService<IAdminTestCaseService>());
                Assert.NotNull(sp.GetRequiredService<IAdminUserReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAdminUserQueries>());
                Assert.NotNull(sp.GetRequiredService<IAdminUserService>());
                Assert.NotNull(sp.GetRequiredService<IAdminTagReadStore>());
                Assert.NotNull(sp.GetRequiredService<IAdminTagQueries>());
                Assert.NotNull(sp.GetRequiredService<IAdminTagService>());
                Assert.NotNull(sp.GetRequiredService<ISubmissionReadStore>());
                Assert.NotNull(sp.GetRequiredService<SubmissionDetailQueries>());
                Assert.NotNull(sp.GetRequiredService<SubmissionHistoryQueries>());
                Assert.NotNull(sp.GetRequiredService<IClock>());
                Assert.NotNull(sp.GetRequiredService<IDomainEventDispatcher>());
            }
        }

        [Fact]
        public void UnitOfWork_SameInstanceWithinScope_DifferentAcrossScopes()
        {
            using (var provider = Build())
            {
                IUnitOfWork a1, a2, b;
                using (var s1 = provider.CreateScope())
                {
                    a1 = s1.ServiceProvider.GetRequiredService<IUnitOfWork>();
                    a2 = s1.ServiceProvider.GetRequiredService<IUnitOfWork>();
                }
                using (var s2 = provider.CreateScope())
                    b = s2.ServiceProvider.GetRequiredService<IUnitOfWork>();

                Assert.Same(a1, a2);
                Assert.NotSame(a1, b);
            }
        }

        [Fact]
        public void AppDbContext_SameInstanceWithinScope_DifferentAcrossScopes()
        {
            using (var provider = Build())
            {
                AppDbContext a1, a2, b;
                using (var s1 = provider.CreateScope())
                {
                    a1 = s1.ServiceProvider.GetRequiredService<AppDbContext>();
                    a2 = s1.ServiceProvider.GetRequiredService<AppDbContext>();
                }
                using (var s2 = provider.CreateScope())
                    b = s2.ServiceProvider.GetRequiredService<AppDbContext>();

                Assert.Same(a1, a2);
                Assert.NotSame(a1, b);
            }
        }

        [Fact]
        public void IClock_IsSingletonAcrossScopes()
        {
            using (var provider = Build())
            {
                IClock a, b;
                using (var s1 = provider.CreateScope()) a = s1.ServiceProvider.GetRequiredService<IClock>();
                using (var s2 = provider.CreateScope()) b = s2.ServiceProvider.GetRequiredService<IClock>();
                Assert.Same(a, b);
            }
        }

        [Fact]
        public void CurrentUser_IsScoped()
        {
            using (var provider = Build())
            {
                ICurrentUser a1, a2, b;
                using (var s1 = provider.CreateScope())
                {
                    a1 = s1.ServiceProvider.GetRequiredService<ICurrentUser>();
                    a2 = s1.ServiceProvider.GetRequiredService<ICurrentUser>();
                }
                using (var s2 = provider.CreateScope())
                    b = s2.ServiceProvider.GetRequiredService<ICurrentUser>();

                Assert.Same(a1, a2);
                Assert.NotSame(a1, b);
            }
        }

        [Fact]
        public void ScopedServices_CannotBeResolvedFromRoot()
        {
            using (var provider = Build())
            {
                Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IUnitOfWork>());
                Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ICurrentUser>());
            }
        }

        [Fact]
        public void ActivatorUtilities_BuildsPageLikeTypeFromScope()
        {
            using (var provider = Build())
            using (var scope = provider.CreateScope())
            {
                var page = ActivatorUtilities.CreateInstance<FakePage>(scope.ServiceProvider);

                Assert.False(page.User.IsAuthenticated);
                Assert.Same(scope.ServiceProvider.GetRequiredService<IUnitOfWork>(), page.Uow);
            }
        }

        [Fact]
        public void DisposingScope_DisposesAppDbContext()
        {
            // A lazily-initialised DbContext cannot prove disposal, so use a probe registered the same way
            // (AddScoped with a factory): the container must dispose it when the request scope ends.
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(Cs);
            services.AddScoped(_ => new DisposeProbe());
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }))
            {
                DisposeProbe probe;
                using (var scope = provider.CreateScope())
                {
                    probe = scope.ServiceProvider.GetRequiredService<DisposeProbe>();
                    Assert.False(probe.Disposed);
                }

                Assert.True(probe.Disposed);
            }
        }

        private sealed class DisposeProbe : IDisposable
        {
            public bool Disposed { get; private set; }
            public void Dispose() { Disposed = true; }
        }
    }
}
