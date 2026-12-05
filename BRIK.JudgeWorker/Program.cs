using System;
using System.Configuration;
using System.Security.Principal;
using System.Threading;
using BRIK.Application;
using BRIK.Application.Judging;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Judging;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.JudgeWorker
{
    /// <summary>
    /// Judge worker entry point and composition root: single instance, configuration, DI, Ctrl+C, then
    /// <see cref="JudgeWorkerHost"/>. User code only ever runs through LocalProcessCodeRunner (Job Object).
    /// </summary>
    internal static class Program
    {
        internal const int ExitOk = 0;
        internal const int ExitConfigurationError = 1;
        internal const int ExitAlreadyRunning = 2;
        internal const int ExitNoHealthySlot = 3;
        internal const int ExitFatal = 4;

        private const string MutexName = @"Global\BRIK.JudgeWorker";
        private const string ConnectionStringName = "Default";

        /// <remarks>
        /// Main is deliberately synchronous (the async loop is awaited with GetAwaiter().GetResult() in <see cref="Run"/>):
        /// a Mutex is owned by the thread that acquired it, so ReleaseMutex in the finally block must run on this same
        /// thread. An async Main could resume on a thread-pool thread and ReleaseMutex would throw.
        /// </remarks>
        private static int Main(string[] args)
        {
            Mutex mutex;
            if (!TryAcquireSingleInstance(out mutex))
            {
                WorkerConsole.Error("Another BRIK.JudgeWorker instance is already running on this machine. Exiting.");
                return ExitAlreadyRunning;
            }

            try
            {
                return Run();
            }
            finally
            {
                mutex.ReleaseMutex();
                mutex.Dispose();
            }
        }

        private static int Run()
        {
            ServiceProvider root;
            bool demoMode;
            try
            {
                var appSettings = ConfigurationManager.AppSettings;
                var services = new ServiceCollection();
                services.AddApplication();
                services.AddInfrastructure(ReadConnectionString());
                services.AddJudgePrograms();
                services.AddJudgeService();
                services.AddJudging(appSettings);   // fail-closed without runner credentials (unless demo mode)

                demoMode = JudgingServiceCollectionExtensions.IsDemoMode(appSettings);
                root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            }
            catch (ConfigurationErrorsException ex)
            {
                WorkerConsole.Error("Configuration error: " + ex.Message);
                return ExitConfigurationError;
            }

            using (root)
            using (var stop = new CancellationTokenSource())
            {
                ConsoleCancelEventHandler onCancel = (sender, e) =>
                {
                    if (stop.IsCancellationRequested) return;   // second Ctrl+C: let the process terminate
                    e.Cancel = true;
                    WorkerConsole.Info("Stop requested: no new submission is claimed; running jobs are cancelled and put back "
                                       + "to Pending. Press Ctrl+C again to force exit.");
                    stop.Cancel();
                };
                Console.CancelKeyPress += onCancel;

                try
                {
                    WorkerConsole.Info("BRIK.JudgeWorker started.");

                    // F-32: before the first job is judged.
                    if (demoMode) WorkerConsole.Info("DEMO MODE: submissions run as " + CurrentUserName());

                    var host = new JudgeWorkerHost(root.GetRequiredService<IServiceScopeFactory>(),
                                                   root.GetRequiredService<IJudgeCapacity>(),
                                                   root.GetRequiredService<JudgeWorkerOptions>());
                    var reason = host.RunAsync(stop.Token).GetAwaiter().GetResult();

                    WorkerConsole.Info("BRIK.JudgeWorker stopped.");
                    return reason == WorkerStopReason.NoHealthySlot ? ExitNoHealthySlot : ExitOk;
                }
                catch (Exception ex)
                {
                    // NF-18: the loop itself never throws; this is a last resort so the reason is visible.
                    WorkerConsole.Error("Fatal error: " + ex);
                    return ExitFatal;
                }
                finally
                {
                    Console.CancelKeyPress -= onCancel;
                }
            }
        }

        /// <exception cref="ConfigurationErrorsException">The connection string is missing or empty.</exception>
        private static string ReadConnectionString()
        {
            var entry = ConfigurationManager.ConnectionStrings[ConnectionStringName];
            if (entry == null || string.IsNullOrWhiteSpace(entry.ConnectionString))
                throw new ConfigurationErrorsException(
                    "Connection string '" + ConnectionStringName + "' is missing. Copy BRIK.JudgeWorker\\" +
                    "ConnectionStrings.example.config to ConnectionStrings.config (gitignored) and rebuild.");

            return entry.ConnectionString;
        }

        /// <summary>
        /// One worker per machine (all judge slots are shared). UnauthorizedAccessException means the mutex exists
        /// but belongs to another account, i.e. another instance is running.
        /// </summary>
        private static bool TryAcquireSingleInstance(out Mutex mutex)
        {
            mutex = null;
            try
            {
                bool createdNew;
                var candidate = new Mutex(true, MutexName, out createdNew);
                if (!createdNew)
                {
                    candidate.Dispose();
                    return false;
                }

                mutex = candidate;
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static string CurrentUserName()
        {
            using (var identity = WindowsIdentity.GetCurrent())
            {
                return identity.Name;
            }
        }
    }
}
