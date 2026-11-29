using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Submissions.Events;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Application.Submissions
{
    public class SubmissionJudgedLogHandlerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        [Fact]
        public async Task HandleAsync_ValidEvent_ReturnsCompletedTask()
        {
            var task = new SubmissionJudgedLogHandler().HandleAsync(
                new SubmissionJudgedEvent(1, 2, 3, Verdict.Accepted, Now), CancellationToken.None);

            Assert.True(task.IsCompleted);
            await task;
        }

        [Fact]
        public void HandleAsync_NullEvent_Throws()
        {
            Action act = () => { new SubmissionJudgedLogHandler().HandleAsync(null, CancellationToken.None); };
            Assert.Throws<ArgumentNullException>(act);
        }

        [Fact]
        public void AddApplication_RegistersExactlyOneSubmissionJudgedHandler()
        {
            var services = new ServiceCollection();
            services.AddApplication();

            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }))
            using (var scope = provider.CreateScope())
            {
                var handlers = scope.ServiceProvider.GetServices<IDomainEventHandler<SubmissionJudgedEvent>>().ToList();
                Assert.Single(handlers);
                Assert.IsType<SubmissionJudgedLogHandler>(handlers[0]);
            }
        }

        [Fact]
        public void AddApplication_NullServices_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ApplicationServiceCollectionExtensions.AddApplication(null));
        }
    }
}
