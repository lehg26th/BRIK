using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Infrastructure.Judging;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.JudgeWorker
{
    /// <summary>
    /// Polling loop of the JudgeWorker (F-24, F-31, NF-14, NF-18, NF-19). Deliberately thin: claiming and
    /// requeueing live in <see cref="IJudgeQueue"/>, judging and the InternalError fallback in <see cref="IJudgeService"/>.
    /// <list type="bullet">
    /// <item>Start-up: every Running submission back to Pending (F-31), retried until the database answers.</item>
    /// <item>Loop: claim at most (healthy slots − running jobs) in a short scope; each job runs in its own scope
    /// (own DbContext); a failing job ends as InternalError and the loop goes on.</item>
    /// <item>Database errors while polling: logged, back-off from <see cref="JudgeWorkerOptions.BackoffFor"/>, reset on success.</item>
    /// <item>A job whose InternalError fallback also failed becomes an orphan (still Running, no slot held) and is
    /// requeued at the next poll where the database answers.</item>
    /// <item>Stop: no new claim, running jobs are cancelled and awaited, then the submissions this worker claimed and
    /// did not finish are put back to Pending (best effort; start-up recovery is the safety net).</item>
    /// </list>
    /// </summary>
    internal sealed class JudgeWorkerHost
    {
        internal static readonly TimeSpan ShutdownGracePeriod = TimeSpan.FromSeconds(30);

        private readonly IServiceScopeFactory _scopes;
        private readonly IJudgeCapacity _capacity;
        private readonly JudgeWorkerOptions _options;

        /// <summary>Submissions claimed by this worker whose result is not saved yet (requeued on stop).</summary>
        private readonly ConcurrentDictionary<int, byte> _inFlight = new ConcurrentDictionary<int, byte>();

        /// <summary>
        /// Subset of <see cref="_inFlight"/> whose job has ENDED but left the submission Running (judging and the
        /// InternalError fallback both failed, e.g. database down). Their task is over, so they hold no slot;
        /// they are put back to Pending as soon as the database answers again.
        /// </summary>
        private readonly ConcurrentDictionary<int, byte> _orphans = new ConcurrentDictionary<int, byte>();

        /// <summary>Consecutive failed polls (touched by the loop only, never by jobs).</summary>
        private int _pollFailures;

        public JudgeWorkerHost(IServiceScopeFactory scopes, IJudgeCapacity capacity, JudgeWorkerOptions options)
        {
            if (scopes == null) throw new ArgumentNullException("scopes");
            if (capacity == null) throw new ArgumentNullException("capacity");
            if (options == null) throw new ArgumentNullException("options");

            _scopes = scopes;
            _capacity = capacity;
            _options = options;
        }

        public async Task<WorkerStopReason> RunAsync(CancellationToken stopping)
        {
            if (!await RecoverAsync(stopping).ConfigureAwait(false)) return WorkerStopReason.Requested;

            WorkerConsole.Info("Polling for pending submissions every " + _options.PollIntervalMs + " ms with "
                               + _capacity.SlotCount + " slot(s). Press Ctrl+C to stop.");

            var reason = WorkerStopReason.Requested;
            var running = new List<Task>();
            while (!stopping.IsCancellationRequested)
            {
                running.RemoveAll(t => t.IsCompleted);
                if (_capacity.HealthyCount == 0)
                {
                    WorkerConsole.Error("No healthy judge slot: every slot is quarantined because it could not be cleaned. "
                                        + "Stopped claiming submissions (pending ones stay Pending). Clean "
                                        + "C:\\brik-judge\\slots\\* (as administrator if needed) and restart the worker.");
                    reason = WorkerStopReason.NoHealthySlot;
                    break;
                }

                await PollOnceAsync(running, stopping).ConfigureAwait(false);
            }

            await DrainAsync(running).ConfigureAwait(false);
            await RequeueOnShutdownAsync().ConfigureAwait(false);
            return reason;
        }

        /// <summary>
        /// One iteration: claim up to the free slots, start the jobs, then wait for the next poll. Never throws:
        /// a database error is logged and followed by the back-off wait (NF-18).
        /// </summary>
        private async Task PollOnceAsync(List<Task> running, CancellationToken stopping)
        {
            var free = Math.Min(_capacity.SlotCount, _capacity.HealthyCount) - running.Count;
            if (free <= 0)
            {
                // Wake up after the poll interval, or as soon as a job finishes and frees a slot (NF-06).
                await WaitAsync(_options.PollIntervalMs, running, stopping).ConfigureAwait(false);
                return;
            }

            IReadOnlyList<int> claimed;
            try
            {
                claimed = await ClaimAsync(free, stopping).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _pollFailures++;
                var backoff = _options.BackoffFor(_pollFailures);
                WorkerConsole.Error("Polling failed (attempt " + _pollFailures + "): " + ex.GetType().Name + ": "
                                    + ex.Message + " Retrying in " + backoff + " ms.");
                await WaitAsync(backoff, null, stopping).ConfigureAwait(false);
                return;
            }

            if (_pollFailures > 0) WorkerConsole.Info("Database reachable again, polling resumed.");
            _pollFailures = 0;

            await RequeueOrphansAsync().ConfigureAwait(false);   // the database just answered

            foreach (var id in claimed)
            {
                var submissionId = id;
                _inFlight.TryAdd(submissionId, 0);
                running.Add(Task.Run(() => JudgeOneAsync(submissionId, stopping)));
            }

            // Something was claimed: re-check free slots right away; otherwise wait for the next poll.
            if (claimed.Count == 0)
                await WaitAsync(_options.PollIntervalMs, running, stopping).ConfigureAwait(false);
        }

        /// <summary>F-31: returns false only when stopped before the recovery succeeded.</summary>
        private async Task<bool> RecoverAsync(CancellationToken stopping)
        {
            var failures = 0;
            while (true)
            {
                try
                {
                    int requeued;
                    using (var scope = _scopes.CreateScope())
                    {
                        requeued = await scope.ServiceProvider.GetRequiredService<IJudgeQueue>()
                                              .RequeueRunningAsync(stopping).ConfigureAwait(false);
                    }

                    // F-31 AC2: no line (and no data change) when nothing was stuck.
                    if (requeued > 0) WorkerConsole.Info("Requeued " + requeued + " stuck submission(s).");
                    return true;
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                {
                    return false;
                }
                catch (Exception ex)
                {
                    failures++;
                    var backoff = _options.BackoffFor(failures);
                    WorkerConsole.Error("Start-up recovery failed (attempt " + failures + "): " + ex.GetType().Name + ": "
                                        + ex.Message + " Retrying in " + backoff + " ms.");
                    if (!await WaitAsync(backoff, null, stopping).ConfigureAwait(false)) return false;
                }
            }
        }

        /// <summary>
        /// M2: puts orphaned submissions back to Pending (only those still Running are touched, so one that got
        /// completed meanwhile is left alone). On failure they stay orphans and are retried at the next poll.
        /// </summary>
        private async Task RequeueOrphansAsync()
        {
            var ids = _orphans.Keys.ToList();
            if (ids.Count == 0) return;

            try
            {
                int requeued;
                using (var scope = _scopes.CreateScope())
                {
                    requeued = await scope.ServiceProvider.GetRequiredService<IJudgeQueue>()
                                          .RequeueAsync(ids, CancellationToken.None).ConfigureAwait(false);
                }

                foreach (var id in ids)
                {
                    _orphans.TryRemove(id, out _);
                    _inFlight.TryRemove(id, out _);
                }

                WorkerConsole.Info("Requeued " + requeued + " of " + ids.Count + " orphaned submission(s).");
            }
            catch (Exception ex)
            {
                WorkerConsole.Error("Could not requeue " + ids.Count + " orphaned submission(s) (" + ex.Message
                                    + "). Retrying at the next poll.");
            }
        }

        private async Task<IReadOnlyList<int>> ClaimAsync(int max, CancellationToken stopping)
        {
            using (var scope = _scopes.CreateScope())
            {
                return await scope.ServiceProvider.GetRequiredService<IJudgeQueue>()
                                  .ClaimPendingAsync(max, stopping).ConfigureAwait(false);
            }
        }

        /// <summary>Never throws: one failing job must not stop the worker (NF-14).</summary>
        private async Task JudgeOneAsync(int submissionId, CancellationToken stopping)
        {
            try
            {
                WorkerConsole.Info("Judging submission " + submissionId + ".");
                using (var scope = _scopes.CreateScope())   // one DbContext per job
                {
                    await scope.ServiceProvider.GetRequiredService<IJudgeService>()
                               .JudgeAsync(submissionId, stopping).ConfigureAwait(false);
                }

                _inFlight.TryRemove(submissionId, out _);
                WorkerConsole.Info("Finished submission " + submissionId + ".");
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                // Stopping: nothing was saved, the submission stays in _inFlight and is requeued on the way out.
                WorkerConsole.Info("Judging of submission " + submissionId + " cancelled by shutdown.");
            }
            catch (Exception ex)
            {
                WorkerConsole.Error("Judging of submission " + submissionId + " failed: " + ex);
                if (await TryMarkInternalErrorAsync(submissionId).ConfigureAwait(false))
                    _inFlight.TryRemove(submissionId, out _);
                else
                    _orphans.TryAdd(submissionId, 0);   // still Running: requeued at the next successful poll (M2)
            }
        }

        private async Task<bool> TryMarkInternalErrorAsync(int submissionId)
        {
            try
            {
                using (var scope = _scopes.CreateScope())   // fresh DbContext: the failed one may hold a broken state
                {
                    await scope.ServiceProvider.GetRequiredService<IJudgeService>()
                               .MarkInternalErrorAsync(submissionId, CancellationToken.None).ConfigureAwait(false);
                }

                return true;
            }
            catch (Exception ex)
            {
                // Left Running: the caller records it as an orphan.
                WorkerConsole.Error("Could not mark submission " + submissionId + " as InternalError: " + ex.Message);
                return false;
            }
        }

        private static async Task DrainAsync(List<Task> running)
        {
            running.RemoveAll(t => t.IsCompleted);
            if (running.Count == 0) return;

            WorkerConsole.Info("Stopping: waiting for " + running.Count + " running job(s) to finish...");
            var all = Task.WhenAll(running);
            var finished = await Task.WhenAny(all, Task.Delay(ShutdownGracePeriod)).ConfigureAwait(false);
            if (finished != all)
                WorkerConsole.Error("Some jobs did not stop within " + ShutdownGracePeriod.TotalSeconds + " s.");
        }

        private async Task RequeueOnShutdownAsync()
        {
            var ids = _inFlight.Keys.Union(_orphans.Keys).ToList();
            if (ids.Count == 0) return;

            try
            {
                int requeued;
                using (var scope = _scopes.CreateScope())
                {
                    requeued = await scope.ServiceProvider.GetRequiredService<IJudgeQueue>()
                                          .RequeueAsync(ids, CancellationToken.None).ConfigureAwait(false);
                }

                WorkerConsole.Info("Requeued " + requeued + " unfinished submission(s) on shutdown.");
            }
            catch (Exception ex)
            {
                WorkerConsole.Error("Could not requeue " + ids.Count + " unfinished submission(s) on shutdown ("
                                    + ex.Message + "). They will be recovered at the next start.");
            }
        }

        /// <summary>
        /// Waits <paramref name="milliseconds"/>, or less when one of <paramref name="wakeUp"/> completes.
        /// Returns false when <paramref name="stopping"/> was signalled. Never throws.
        /// </summary>
        private static async Task<bool> WaitAsync(int milliseconds, IReadOnlyCollection<Task> wakeUp, CancellationToken stopping)
        {
            using (var delayCts = CancellationTokenSource.CreateLinkedTokenSource(stopping))
            {
                var delay = Task.Delay(milliseconds, delayCts.Token);
                if (wakeUp == null || wakeUp.Count == 0)
                {
                    await Task.WhenAny(delay).ConfigureAwait(false);
                }
                else
                {
                    var tasks = new List<Task>(wakeUp.Count + 1) { delay };
                    tasks.AddRange(wakeUp);
                    await Task.WhenAny(tasks).ConfigureAwait(false);
                }

                delayCts.Cancel();   // release the timer early when a job woke us up
            }

            return !stopping.IsCancellationRequested;
        }
    }
}
