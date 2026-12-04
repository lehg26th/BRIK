using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Judging.Profiles;
using BRIK.Infrastructure.Judging.Sandbox;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>
    /// <see cref="ICodeRunner"/> that compiles/runs user code as child processes of the worker, each in a
    /// Job Object and (when configured) under the low-privilege brik-runner account, inside a fixed slot.
    /// </summary>
    internal sealed class LocalProcessCodeRunner : ICodeRunner
    {
        internal const int CleanAttempts = 3;
        internal const int CleanRetryDelayMs = 100;

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private readonly LanguageProfileFactory _profiles;
        private readonly ProcessRunner _processRunner;
        private readonly SlotPool _slots;
        private readonly JudgeOptions _options;

        public LocalProcessCodeRunner(
            LanguageProfileFactory profiles, ProcessRunner processRunner, SlotPool slots, JudgeOptions options)
        {
            if (profiles == null) throw new ArgumentNullException("profiles");
            if (processRunner == null) throw new ArgumentNullException("processRunner");
            if (slots == null) throw new ArgumentNullException("slots");
            if (options == null) throw new ArgumentNullException("options");
            if (slots.SlotCount > options.SlotCount)
                throw new ArgumentException("Slot pool is larger than the configured slot count.", "slots");

            _profiles = profiles;
            _processRunner = processRunner;
            _slots = slots;
            _options = options;
        }

        /// <exception cref="InvalidOperationException">Every slot is quarantined (no healthy judge slot).</exception>
        public async Task<ISandboxSession> StartAsync(
            Language language, string sourceCode, SandboxLimits limits, CancellationToken ct)
        {
            if (sourceCode == null) throw new ArgumentNullException("sourceCode");
            if (limits == null) throw new ArgumentNullException("limits");

            // Unsupported language fails before a slot is taken.
            var profile = _profiles.Get(language);

            Exception lastSlotError = null;
            while (true)
            {
                int slot;
                try
                {
                    slot = await _slots.RentAsync(ct).ConfigureAwait(false);
                }
                catch (InvalidOperationException ex)
                {
                    // All slots quarantined: surface the last concrete cause for the log.
                    if (lastSlotError == null) throw;
                    throw new InvalidOperationException(ex.Message, lastSlotError);
                }

                var slotDir = _options.GetSlotDirectory(slot);
                try
                {
                    await PrepareSlotAsync(slotDir, profile.SourceFileName, sourceCode, ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (IsSlotFault(ex))
                {
                    // Poisoned / missing slot: take it out of service and try another one.
                    QuarantineSlot(_slots, slot, slotDir, ex);
                    lastSlotError = ex;
                    continue;
                }
                catch
                {
                    // Cancellation etc.: the slot itself is fine (the next rent cleans it again).
                    _slots.Return(slot);
                    throw;
                }

                return new LocalSandboxSession(slot, slotDir, profile, limits, _processRunner, _slots, _options);
            }
        }

        /// <summary>Errors meaning "this slot directory is unusable" (as opposed to cancellation or bugs).</summary>
        internal static bool IsSlotFault(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException;
        }

        /// <summary>Quarantines a rented slot and logs why (paths are fine here: worker log, never shown to users).</summary>
        internal static void QuarantineSlot(SlotPool pool, int slot, string slotDir, Exception reason)
        {
            pool.Quarantine(slot);
            Trace.TraceError(
                "Judge slot {0} ({1}) QUARANTINED until the worker restarts: {2}: {3}. Healthy slots left: {4}/{5}.",
                slot, slotDir, reason.GetType().Name, reason.Message, pool.HealthyCount, pool.SlotCount);
        }

        private static async Task PrepareSlotAsync(string slotDir, string sourceFileName, string sourceCode, CancellationToken ct)
        {
            if (!Directory.Exists(slotDir))
            {
                // Not created here on purpose: only setup-local-judge.ps1 grants brik-runner Modify on slots.
                throw new DirectoryNotFoundException(
                    "Judge slot directory is missing: " + slotDir + ". Run setup-local-judge.ps1 with a matching -Slots.");
            }

            // Never leak files from the previous job into this one.
            await CleanWithRetryAsync(slotDir, ct).ConfigureAwait(false);
            File.WriteAllText(Path.Combine(slotDir, sourceFileName), sourceCode, Utf8NoBom);
        }

        /// <summary>
        /// A just-terminated process (or antivirus scanning main.exe) can hold a file for a moment.
        /// </summary>
        private static async Task CleanWithRetryAsync(string slotDir, CancellationToken ct)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    SlotDirectory.Clean(slotDir);
                    return;
                }
                catch (Exception ex) when (IsSlotFault(ex) && attempt < CleanAttempts)
                {
                }

                await Task.Delay(CleanRetryDelayMs, ct).ConfigureAwait(false);
            }
        }
    }
}
