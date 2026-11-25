using System;

namespace BRIK.JudgeWorker
{
    /// <summary>
    /// Judge worker entry point. Polling of pending submissions is added in a later phase.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.WriteLine("[{0:O}] BRIK.JudgeWorker started (skeleton, no polling yet). Exiting.", DateTime.UtcNow);
            return 0;
        }
    }
}
