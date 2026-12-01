using System;
using System.IO;

namespace NavalBallistaOperator157
{
    /// <summary>
    /// File log next to the module DLL. Never throws; diagnostics must not affect play.
    /// </summary>
    internal static class Log
    {
        private static readonly object Sync = new object();

        internal static string Path
        {
            get
            {
                try
                {
                    string dir = System.IO.Path.GetDirectoryName(typeof(Log).Assembly.Location);
                    return System.IO.Path.Combine(dir ?? string.Empty, "NavalBallistaOperator157.log");
                }
                catch
                {
                    return "NavalBallistaOperator157.log";
                }
            }
        }

        internal static void Write(string line)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(Path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + line + Environment.NewLine);
                }
            }
            catch
            {
                // Logging is cosmetic.
            }
        }
    }
}
