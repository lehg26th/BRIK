using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Diagnostics;
using BRIK.Application.Judging;
using BRIK.Infrastructure.Judging.Profiles;
using BRIK.Infrastructure.Judging.Sandbox;
using BRIK.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>
    /// Registers the local code runner. ONLY the JudgeWorker composition root may call this:
    /// the web project must never be able to run user code.
    /// </summary>
    public static class JudgingServiceCollectionExtensions
    {
        /// <summary>Explicit opt-in to run user code as the worker's own account (no ACL/firewall isolation).</summary>
        internal const string AllowDemoModeKey = "Judge:AllowDemoMode";

        internal const string DemoModeWarning =
            "DEMO MODE: Judge:RunnerUser/Judge:RunnerPassword are not configured, so submitted code runs as the " +
            "worker's own Windows account with Job Object limits only (it can read project files such as " +
            "ConnectionStrings.config and use the network). Never expose this worker to untrusted users.";

        internal const string MissingCredentialsMessage =
            "Judge runner credentials are missing. Copy BRIK.JudgeWorker\\AppSettings.secrets.example.config to " +
            "AppSettings.secrets.config (gitignored) and set both Judge:RunnerUser and Judge:RunnerPassword to the " +
            "account created by setup-local-judge.ps1. To knowingly run WITHOUT isolation on a personal machine, " +
            "set Judge:AllowDemoMode to true in App.config instead.";

        /// <summary>
        /// Reads Judge:Root/Slots/CompileTimeoutMs/ExecOverheadMs/PollIntervalMs and Judge:RunnerUser/RunnerPassword.
        /// Fail-closed: without both runner credentials this throws, unless Judge:AllowDemoMode is "true";
        /// then it runs in DEMO MODE and writes a Trace warning (the worker should also print
        /// a banner, see <see cref="IsDemoMode"/>). When credentials exist the flag is ignored.
        /// </summary>
        /// <exception cref="ConfigurationErrorsException">
        /// Invalid Judge:* values, or credentials missing while demo mode is not allowed.
        /// </exception>
        public static IServiceCollection AddJudging(this IServiceCollection services, NameValueCollection appSettings)
        {
            if (appSettings == null) throw new ArgumentNullException("appSettings");

            var options = JudgeOptions.FromAppSettings(appSettings);
            var workerOptions = JudgeWorkerOptions.FromAppSettings(appSettings);
            var credentials = RunnerCredentials.FromAppSettings(appSettings);
            if (credentials == null)
            {
                if (!IsDemoModeAllowed(appSettings))
                    throw new ConfigurationErrorsException(MissingCredentialsMessage);

                Trace.TraceWarning(DemoModeWarning);
            }

            services.AddSingleton(workerOptions);
            return services.AddJudging(options, credentials);
        }

        /// <summary>True when no brik-runner credentials are configured (user code would run as the worker user).</summary>
        public static bool IsDemoMode(NameValueCollection appSettings)
        {
            if (appSettings == null) throw new ArgumentNullException("appSettings");
            return RunnerCredentials.FromAppSettings(appSettings) == null;
        }

        /// <summary>
        /// Strict parse of Judge:AllowDemoMode: missing/empty → false; "true"/"false" (any case, trimmed);
        /// anything else (e.g. "yes", "1") → ConfigurationErrorsException so a typo never enables demo mode.
        /// </summary>
        internal static bool IsDemoModeAllowed(NameValueCollection appSettings)
        {
            if (appSettings == null) throw new ArgumentNullException("appSettings");

            var raw = appSettings[AllowDemoModeKey];
            if (string.IsNullOrWhiteSpace(raw)) return false;

            var value = raw.Trim();
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)) return false;

            throw new ConfigurationErrorsException(
                "Invalid judge configuration: '" + AllowDemoModeKey + "' must be 'true' or 'false'.");
        }

        /// <param name="credentials">null = DEMO MODE (no fail-closed check: for tests and explicit callers).</param>
        internal static IServiceCollection AddJudging(
            this IServiceCollection services, JudgeOptions options, RunnerCredentials credentials)
        {
            if (services == null) throw new ArgumentNullException("services");
            if (options == null) throw new ArgumentNullException("options");

            services.AddSingleton(options);
            services.AddSingleton(new ProcessRunner(credentials));
            var slotPool = new SlotPool(options.SlotCount);
            services.AddSingleton(slotPool);
            services.AddSingleton<IJudgeCapacity>(slotPool);   // same instance: the loop sees quarantined slots
            services.AddSingleton<ILanguageProfile, PythonProfile>();
            services.AddSingleton<ILanguageProfile, CSharpProfile>();
            services.AddSingleton<ILanguageProfile, CppProfile>();
            services.AddSingleton<LanguageProfileFactory>();
            services.AddSingleton<ICodeRunner, LocalProcessCodeRunner>();

            // Worker-only queue (F-24/F-31): never registered by AddInfrastructure, so the web cannot claim jobs.
            services.AddScoped<IJudgeQueue, EfJudgeQueue>();
            services.TryAddSingleton(new JudgeWorkerOptions(JudgeWorkerOptions.DefaultPollIntervalMs));
            return services;
        }
    }
}
