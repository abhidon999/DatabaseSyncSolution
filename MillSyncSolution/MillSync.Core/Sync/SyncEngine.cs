using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MillSync.Core.Configuration;
using MillSync.Core.Logging;
using MillSync.Core.Models;
using MillSync.Core.Utils;

namespace MillSync.Core.Sync
{
    public static class SyncEngine
    {
        public static void Run(string sqlConn, string oracleConn)
        {
            Logger.Info("======================================");
            Logger.Info("===== SYNC ENGINE STARTED =====");
            Logger.Info("======================================");

            try
            {
                Logger.Info("Loading JSON configuration...");

                //---------------------------------------------------
                // Load Sync Configuration from JSON
                //---------------------------------------------------
                JsonSyncRoot config = JsonConfigReader.Load();

                Logger.Info("JSON Loaded Successfully");

                //---------------------------------------------------
                // Validate configuration exists
                //---------------------------------------------------
                if (config == null ||
                    config.SyncTables == null ||
                    config.SyncTables.Count == 0)
                {
                    Logger.Error("No Sync Configuration Found");
                    return;
                }

                Logger.Info($"Tables found in JSON: {config.SyncTables.Count}");

                List<Task> tasks = new List<Task>();

                int maxParallelTables = SystemMonitor.GetAdaptiveParallelLimit(); ;
                Logger.Info($"Adaptive Parallel Limit : {maxParallelTables}");

                //---------------------------------------------------
                // FIXED: Semaphore declared properly
                //---------------------------------------------------
                SemaphoreSlim semaphore = new SemaphoreSlim(maxParallelTables);

                //---------------------------------------------------
                // LOOP THROUGH ALL CONFIGURED TABLES
                //---------------------------------------------------
                foreach (JsonSyncTable table in config.SyncTables)
                {
                    semaphore.Wait();

                    var task = Task.Run(() =>
                    {
                        try
                        {
                            Logger.Info("--------------------------------------");
                            Logger.Info($"SYNC NAME   : {table.SyncName}");
                            Logger.Info($"DIRECTION   : {table.Direction}");
                            Logger.Info($"SOURCE      : {table.SourceTable}");
                            Logger.Info($"DESTINATION : {table.DestinationTable}");
                            Logger.Info("--------------------------------------");

                            //---------------------------------------------------
                            // JSON BASED PROCESSOR
                            //---------------------------------------------------
                            GenericJsonProcessor.Process(
                                table,
                                sqlConn,
                                oracleConn);
                        }
                        catch (Exception ex)
                        {
                            //---------------------------------------------------
                            // TABLE LEVEL FAILURE ISOLATION
                            //---------------------------------------------------
                            Logger.Error($"FAILED TABLE : {table.SyncName}");
                            Logger.Error(ex);
                        }
                        finally
                        {
                            //---------------------------------------------------
                            // VERY IMPORTANT
                            // release semaphore slot
                            //---------------------------------------------------
                            semaphore.Release();
                        }
                    });

                    tasks.Add(task);
                }

                //---------------------------------------------------
                // WAIT FOR ALL TABLES
                //---------------------------------------------------
                Task.WaitAll(tasks.ToArray());
            }
            catch (Exception ex)
            {
                //---------------------------------------------------
                // ENGINE LEVEL FAILURE
                //---------------------------------------------------
                Logger.Error("SYNC ENGINE CRASHED");
                Logger.Error(ex);
            }

            Logger.Info("======================================");
            Logger.Info("===== SYNC ENGINE COMPLETED =====");
            Logger.Info("======================================");
        }
    }
}