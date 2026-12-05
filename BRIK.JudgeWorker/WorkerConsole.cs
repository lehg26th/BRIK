using System;
using System.Globalization;

namespace BRIK.JudgeWorker
{
    /// <summary>Timestamped console log of the worker (Console is thread-safe). Never log source code or test data.</summary>
    internal static class WorkerConsole
    {
        public static void Info(string message)
        {
            Console.Out.WriteLine(Format(message));
        }

        public static void Error(string message)
        {
            Console.Error.WriteLine(Format("ERROR " + message));
        }

        private static string Format(string message)
        {
            return "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "] " + message;
        }
    }
}
