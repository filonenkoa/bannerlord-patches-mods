using System;
using System.IO;
using System.Text;

namespace SmithingEssentialsAllItems
{
    internal static class Log
    {
        private static readonly object Sync = new object();
        private static string _path;

        public static void Write(string message)
        {
            try
            {
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine;

                lock (Sync)
                {
                    if (_path == null)
                    {
                        string directory = Path.GetDirectoryName(typeof(Log).Assembly.Location);
                        if (string.IsNullOrEmpty(directory))
                        {
                            directory = ".";
                        }

                        _path = Path.Combine(directory, "SmithingEssentialsAllItems.log");
                    }

                    File.AppendAllText(_path, line, Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never break the patch.
            }
        }
    }
}
