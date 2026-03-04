using System.Diagnostics;
using System.Threading;

namespace MillSync.Core.Utils
{
    public static class SystemMonitor
    {
        private static PerformanceCounter cpuCounter =
            new PerformanceCounter("Processor", "% Processor Time", "_Total");

        public static int GetCpuUsage()
        {
            cpuCounter.NextValue();
            Thread.Sleep(500);
            return (int)cpuCounter.NextValue();
        }

        public static int GetAdaptiveParallelLimit()
        {
            int cpu = GetCpuUsage();

            if (cpu < 40)
                return 8;

            if (cpu < 60)
                return 6;

            if (cpu < 80)
                return 4;

            return 2;
        }
    }
}