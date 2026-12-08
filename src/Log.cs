using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TappoHelper
{
    /// <summary>Very small thread-safe file logger.</summary>
    internal static class Log
    {
        private static readonly object Sync = new object();
        private static string _filePath;
        private static readonly List<string> Recent = new List<string>();

        public static string FilePath { get { return _filePath; } }
        public static string DirectoryPath { get { return _filePath == null ? null : Path.GetDirectoryName(_filePath); } }

        public static void Init(string logDirectory)
        {
            try
            {
                Directory.CreateDirectory(logDirectory);
                _filePath = Path.Combine(logDirectory, "helper-" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
            }
            catch
            {
                _filePath = null;
            }
        }

        public static void Info(string message) { Write("INFO", message); }
        public static void Warn(string message) { Write("WARN", message); }
        public static void Error(string message) { Write("ERROR", message); }

        private static void Write(string level, string message)
        {
            string line = string.Format(CultureInfo.InvariantCulture, "[{0:yyyy-MM-dd HH:mm:ss}][{1}] {2}",
                DateTime.Now, level, message);
            lock (Sync)
            {
                Recent.Add(line);
                if (Recent.Count > 300) Recent.RemoveAt(0);
                if (_filePath != null)
                {
                    try { File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8); }
                    catch { }
                }
            }
        }

        public static List<string> GetRecent()
        {
            lock (Sync) { return new List<string>(Recent); }
        }

        public static void CleanupOldLogs(string logDirectory, int keepDays)
        {
            try
            {
                if (keepDays <= 0) keepDays = 7;
                foreach (string f in Directory.GetFiles(logDirectory, "helper-*.log"))
                {
                    try
                    {
                        if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-keepDays)) File.Delete(f);
                    }
                    catch { }
                }
            }
            catch { }
        }
    }
}
