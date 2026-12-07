using System;
using BRIK.Application.Abstractions;
using BRIK.Domain.Interfaces;
using BRIK.Infrastructure.Events;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using BRIK.Infrastructure.Persistence.Repositories;
using BRIK.Infrastructure.Security;
using BRIK.Infrastructure.Time;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Infrastructure
{
    /// <summary>
    /// Registers persistence and system services. One AppDbContext per scope
    /// (web: per request; JudgeWorker: per job), shared by every repository and the unit of work.
    /// </summary>
    public static class InfrastructureServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
        {
            if (services == null) throw new ArgumentNullException("services");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string is required.", "connectionString");

            services.AddScoped(_ => new AppDbContext(connectionString));   // disposed with the scope
            services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IProblemRepository, ProblemRepository>();
            services.AddScoped<ITagRepository, TagRepository>();
            services.AddScoped<ISubmissionRepository, SubmissionRepository>();
            services.AddScoped<ICommentRepository, CommentRepository>();
            services.AddScoped<IStatsReadStore, EfStatsReadStore>();
            services.AddScoped<IAccountProfileReadStore, EfAccountProfileReadStore>();
            services.AddScoped<IAdminOverviewReadStore, EfAdminOverviewReadStore>();
            services.AddScoped<IAdminProblemReadStore, EfAdminProblemReadStore>();
            services.AddScoped<IAdminSubmissionReadStore, EfAdminSubmissionReadStore>();
            services.AddScoped<IAdminTestCaseReadStore, EfAdminTestCaseReadStore>();
            services.AddScoped<IAdminUserReadStore, EfAdminUserReadStore>();
            services.AddScoped<IAdminTagReadStore, EfAdminTagReadStore>();
            services.AddScoped<ISubmissionReadStore, EfSubmissionReadStore>();
            services.AddScoped<ICommentReadStore, EfCommentReadStore>();

            services.AddSingleton<IClock, SystemClock>();
            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
            services.AddSingleton<IRateLimiter, MemoryRateLimiter>();
            return services;
        }
    }
}
