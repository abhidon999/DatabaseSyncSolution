using System;
using System.IO;
using System.Text;
using System.Threading;

namespace MillSync.Core.Logging
{
    public static class Logger
    {
        private static readonly object _lock = new object();
        private static readonly string logPath = @"C:\MillSyncLogs\";

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Warn(string message)
        {
            Write("WARNING", message, null);
        }

        public static void Error(string message)
        {
            Write("ERROR", message, null);
        }

        public static void Error(Exception ex)
        {
            Write("ERROR", ex.Message, ex);
        }

        private static void Write(string level, string message, Exception ex)
        {
            lock (_lock)
            {
                if (!Directory.Exists(logPath))
                    Directory.CreateDirectory(logPath);

                string fileName = Path.Combine(
                    logPath,
                    "MillSync_" + DateTime.Now.ToString("yyyyMMdd") + ".log");

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("=================================================");
                sb.AppendLine("Time       : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("Level      : " + level);
                sb.AppendLine("Thread Id  : " + Thread.CurrentThread.ManagedThreadId);
                sb.AppendLine("Message    : " + message);

                if (ex != null)
                {
                    sb.AppendLine("Exception  : " + ex.GetType().FullName);
                    sb.AppendLine("StackTrace : " + ex.StackTrace);
                    if (ex.InnerException != null)
                        sb.AppendLine("InnerError : " + ex.InnerException.Message);
                }

                sb.AppendLine("=================================================");
                sb.AppendLine();

                // Write to file
                File.AppendAllText(fileName, sb.ToString());

                // Write to console
                System.Console.WriteLine(sb.ToString());
            }
        }
    }
}