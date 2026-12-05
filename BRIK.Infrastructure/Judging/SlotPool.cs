using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;

namespace BRIK.Infrastructure.Judging
{
    /// <summary>
    /// Fixed set of working slots (C:\brik-judge\slots\0..N-1). The number of slots is the number of
    /// submissions judged in parallel. Slot dirs are fixed so the firewall can block slots\N\main.exe by path.
    /// <para>
    /// A slot that cannot be cleaned (user code left something the worker cannot delete) is
    /// <see cref="Quarantine">quarantined</see>: it is never handed out again until the worker restarts,
    /// so one poisoned slot cannot stop judging. When every slot is quarantined, renting fails fast.
    /// </para>
    /// <para>Also exposed as <see cref="IJudgeCapacity"/> (same singleton) so the worker loop sizes its claims on it.</para>
    /// </summary>
    internal sealed class SlotPool : IJudgeCapacity
    {
        internal const string NoHealthySlotMessage =
            "No healthy judge slot: every slot is quarantined because it could not be cleaned. " +
            "Clean C:\\brik-judge\\slots\\* manually (as administrator if needed) and restart the worker.";

        private const int StateFree = 0;
        private const int StateRented = 1;
        private const int StateQuarantined = 2;

        private readonly ConcurrentBag<int> _free;
        private readonly SemaphoreSlim _available;
        private readonly int[] _states;
        private int _healthyCount;

        public SlotPool(int slotCount)
        {
            if (slotCount <= 0) throw new ArgumentOutOfRangeException("slotCount", slotCount, "Slot count must be greater than 0.");

            SlotCount = slotCount;
            _free = new ConcurrentBag<int>(Enumerable.Range(0, slotCount));
            _available = new SemaphoreSlim(slotCount, slotCount);
            _states = new int[slotCount];
            _healthyCount = slotCount;
        }

        public int SlotCount { get; private set; }

        /// <summary>Number of slots currently free (meaningless once <see cref="HealthyCount"/> is 0).</summary>
        public int AvailableCount { get { return _available.CurrentCount; } }

        /// <summary>Slots not quarantined (free or rented).</summary>
        public int HealthyCount { get { return Volatile.Read(ref _healthyCount); } }

        public bool IsQuarantined(int slot)
        {
            CheckRange(slot);
            return Volatile.Read(ref _states[slot]) == StateQuarantined;
        }

        /// <summary>Waits until a healthy slot is free and takes it.</summary>
        /// <exception cref="InvalidOperationException">Every slot is quarantined.</exception>
        public async Task<int> RentAsync(CancellationToken ct)
        {
            ThrowIfNoHealthySlot();
            await _available.WaitAsync(ct).ConfigureAwait(false);

            int slot;
            if (!_free.TryTake(out slot))
            {
                // Woken because the last healthy slot was quarantined: pass the wake-up on to the next waiter.
                _available.Release();
                ThrowIfNoHealthySlot();
                throw new InvalidOperationException("Slot pool is inconsistent: semaphore granted but no free slot.");
            }

            Volatile.Write(ref _states[slot], StateRented);
            return slot;
        }

        /// <summary>Gives a rented, clean slot back. Each rented slot must be returned or quarantined exactly once.</summary>
        public void Return(int slot)
        {
            CheckRange(slot);
            TransitionFromRented(slot, StateFree);

            _free.Add(slot);
            _available.Release();
        }

        /// <summary>
        /// Takes a rented slot out of service for the lifetime of the pool (until the worker restarts).
        /// </summary>
        public void Quarantine(int slot)
        {
            CheckRange(slot);
            TransitionFromRented(slot, StateQuarantined);

            if (Interlocked.Decrement(ref _healthyCount) == 0)
            {
                // Nothing will ever be returned again: wake one waiter, which wakes the next (see RentAsync).
                _available.Release();
            }
        }

        private void TransitionFromRented(int slot, int newState)
        {
            if (Interlocked.CompareExchange(ref _states[slot], newState, StateRented) != StateRented)
                throw new InvalidOperationException("Slot " + slot + " is not rented.");
        }

        private void ThrowIfNoHealthySlot()
        {
            if (HealthyCount == 0) throw new InvalidOperationException(NoHealthySlotMessage);
        }

        private void CheckRange(int slot)
        {
            if (slot < 0 || slot >= SlotCount) throw new ArgumentOutOfRangeException("slot", slot, "Unknown slot.");
        }
    }
}
