namespace BRIK.JudgeWorker
{
    internal enum WorkerStopReason
    {
        /// <summary>Ctrl+C (or the token passed to the host) was signalled.</summary>
        Requested = 0,

        /// <summary>Every slot is quarantined: nothing can be judged until the slots are cleaned and the worker restarts.</summary>
        NoHealthySlot = 1
    }
}
