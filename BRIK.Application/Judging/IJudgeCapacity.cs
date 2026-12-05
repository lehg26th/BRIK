namespace BRIK.Application.Judging
{
    /// <summary>
    /// Parallelism of the judge machine as seen by the worker loop (F-24: number of jobs in parallel = number of slots).
    /// </summary>
    public interface IJudgeCapacity
    {
        /// <summary>Configured number of slots (Judge:Slots).</summary>
        int SlotCount { get; }

        /// <summary>Slots still usable (not quarantined). 0 = nothing can be judged until the worker restarts.</summary>
        int HealthyCount { get; }
    }
}
