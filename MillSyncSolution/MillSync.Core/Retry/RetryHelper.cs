using System;
using System.Diagnostics;
using System.Threading;
using MillSync.Core.Logging;

namespace MillSync.Core.Retry
{
    public static class RetryHelper
    {
        public static void Execute(Action action, string name)
        {
            int maxAttempts = 3;
            int delay = 5000;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                Stopwatch sw = Stopwatch.StartNew();

                try
                {
                    Logger.Info($"{name} - Attempt {attempt} started");

                    action();

                    sw.Stop();
                    Logger.Info($"{name} - Attempt {attempt} succeeded in {sw.ElapsedMilliseconds} ms");
                    return;
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    Logger.Error($"{name} - Attempt {attempt} failed after {sw.ElapsedMilliseconds} ms");
                    Logger.Error(ex);

                    if (attempt == maxAttempts)
                    {
                        Logger.Error($"{name} - All attempts failed.");
                        throw;
                    }

                    Logger.Warn($"{name} - Retrying in 5 seconds...");
                    Thread.Sleep(delay);
                }
            }
        }
    }
}