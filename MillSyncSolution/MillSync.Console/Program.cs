using System;
using System.Timers;
using MillSync.Core.Health;
using MillSync.Core.Retry;
using MillSync.Core.Sync;
using MillSync.Core.Logging;
using System.Configuration;

namespace MillSync.Runner
{
    class Program
    {
        private static Timer _timer;

        static void Main(string[] args)
        {
            Logger.Info("Mill Sync Console Started");

            _timer = new Timer(5000);
            _timer.AutoReset = false;
            _timer.Elapsed += RunSync;
            _timer.Start();

            System.Console.WriteLine("Data processing will begin shortly...");
            System.Console.ReadLine();
        }

        private static void RunSync(object sender, ElapsedEventArgs e)
        {
            try
            {
                string sqlConn = ConfigurationManager.ConnectionStrings["SqlConn"].ConnectionString;
                string oracleConn = ConfigurationManager.ConnectionStrings["OracleConn"].ConnectionString;

                if (HealthCheck.IsHealthy(sqlConn, oracleConn))
                {
                    RetryHelper.Execute(() => SyncEngine.Run(sqlConn, oracleConn), "GENERIC MULTI TABLE SYNC");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
            finally
            {
                _timer.Start();
            }
        }
    }
}