using System;
using System.Linq;
using BRIK.Application.Abstractions;
using BRIK.Application.Problems;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Problems.Templates;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure
{
    public class ProblemWorkspaceCompositionTests
    {
        private const string Cs = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK_Unit_NeverCreated;Integrated Security=True";

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return false; } }
            public int? UserId { get { return null; } }
            public string UserName { get { return null; } }
            public bool IsAdmin { get { return false; } }
        }

        private static ServiceProvider Build(Action<IServiceCollection> extra)
        {
            var services = new ServiceCollection();
            services.AddScoped(_ => new AppDbContext(Cs));
            services.AddScoped<ICurrentUser, StubCurrentUser>();
            services.AddProblemReadStore();
            extra(services);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        [Fact]
        public void AddProblemQueries_CalledTwiceWithAddCodeTemplates_DoesNotDuplicateRegistrations()
        {
            var services = new ServiceCollection();
            services.AddCodeTemplates();
            services.AddProblemQueries();
            services.AddProblemQueries();
            services.AddCodeTemplates();

            Assert.Equal(1, services.Count(d => d.ServiceType == typeof(FunctionSignatureParser)));
            Assert.Equal(1, services.Count(d => d.ServiceType == typeof(ICodeTemplateGenerator)));
            Assert.Equal(3, services.Count(d => d.ServiceType == typeof(ILanguageCodeTemplateStrategy)));
        }

        [Fact]
        public void AddProblemQueries_RegistersWorkspaceQueriesAsScoped()
        {
            var services = new ServiceCollection();
            services.AddProblemQueries();

            var descriptor = services.Single(d => d.ServiceType == typeof(IProblemWorkspaceQueries));
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
            Assert.Equal(typeof(ProblemWorkspaceQueries), descriptor.ImplementationType);
        }

        [Fact]
        public void ResolveWorkspaceQueries_WithValidateOnBuildAndScopes_Succeeds()
        {
            using (var root = Build(s => s.AddProblemQueries()))
            using (var scope = root.CreateScope())
            {
                var queries = scope.ServiceProvider.GetRequiredService<IProblemWorkspaceQueries>();
                Assert.IsType<ProblemWorkspaceQueries>(queries);
            }
        }

        [Fact]
        public void ResolveWorkspaceQueries_CalledTwiceRegistration_StillSucceeds()
        {
            using (var root = Build(s => { s.AddProblemQueries(); s.AddCodeTemplates(); s.AddProblemQueries(); }))
            using (var scope = root.CreateScope())
            {
                Assert.NotNull(scope.ServiceProvider.GetRequiredService<IProblemWorkspaceQueries>());
                Assert.Same(
                    scope.ServiceProvider.GetRequiredService<IProblemWorkspaceQueries>(),
                    scope.ServiceProvider.GetRequiredService<IProblemWorkspaceQueries>());
            }
        }

        [Fact]
        public void ResolveWorkspaceQueries_FromRoot_ThrowsBecauseScoped()
        {
            using (var root = Build(s => s.AddProblemQueries()))
            {
                Assert.Throws<InvalidOperationException>(() => root.GetRequiredService<IProblemWorkspaceQueries>());
            }
        }
    }
}
