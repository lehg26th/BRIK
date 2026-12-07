using System;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Admin;
using BRIK.Application.Comments;
using BRIK.Application.Problems.Signatures;
using BRIK.Application.Statistics;
using BRIK.Application.Submissions;
using BRIK.Application.Submissions.Events;
using BRIK.Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application
{
    /// <summary>Registers Application services. Called once from the composition root (web, JudgeWorker).</summary>
    public static class ApplicationServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            if (services == null) throw new ArgumentNullException("services");

            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IAccountProfileService, AccountProfileService>();
            services.AddScoped<IAdminAccessService, AdminAccessService>();
            services.AddScoped<IAdminOverviewQueries, AdminOverviewQueries>();
            services.AddScoped<IAdminProblemQueries, AdminProblemQueries>();
            services.AddScoped<IAdminProblemService, AdminProblemService>();
            services.AddScoped<IAdminSubmissionQueries, AdminSubmissionQueries>();
            services.AddScoped<IAdminTestCaseQueries, AdminTestCaseQueries>();
            services.AddScoped<IAdminTestCaseService, AdminTestCaseService>();
            services.AddScoped<IAdminUserQueries, AdminUserQueries>();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IAdminTagQueries, AdminTagQueries>();
            services.AddScoped<IAdminTagService, AdminTagService>();
            services.AddScoped<IStatsService, StatsService>();
            services.AddScoped<ICommentService, CommentService>();
            services.AddScoped<ISubmissionService, SubmissionService>();
            services.AddScoped<SubmissionDetailQueries>();
            services.AddScoped<SubmissionHistoryQueries>();

            // Domain event handlers: AddTransient (stateless); their dependencies are resolved from the
            // current scope. Q-30: SubmissionJudgedEvent is only logged.
            services.AddTransient<IDomainEventHandler<SubmissionJudgedEvent>, SubmissionJudgedLogHandler>();

            // T09: BR-24 signature parser and BR-25 test case validator are stateless and deterministic,
            // so one instance is shared (no interface: tests use the real classes).
            services.AddSingleton<FunctionSignatureParser>();
            services.AddSingleton<TestCaseFormatValidator>();

            return services;
        }
    }
}
