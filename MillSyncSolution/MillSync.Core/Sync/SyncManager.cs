using System;
using System.Data.SqlClient;
using Oracle.ManagedDataAccess.Client;
using MillSync.Core.Logging;
using MillSync.Core.Models;
using System.Collections.Generic;

namespace MillSync.Core.Sync
{
    public static class SyncManager
    {
        public static void SyncSqlToOracle(string sqlConn, string oracleConn)
        {
            Logger.Info("Starting SQL → Oracle Sync");
            Logger.Info("HEARTBEAT → Sync service running at " + DateTime.Now);

            using (SqlConnection sql = new SqlConnection(sqlConn))
            using (OracleConnection ora = new OracleConnection(oracleConn))
            {
                sql.Open();
                ora.Open();

                OracleTransaction oraTrans = ora.BeginTransaction();

                try
                {
                    string sqlQuery = @"
                SELECT * FROM T_MILL_L3L2
                WHERE ISNULL(sync_status,'PENDING') <> 'SUCCESS'";

                    // Read all records first
                    //var records = new System.Collections.Generic.List<(DateTime, int)>();
                    List<SyncRecord> records = new List<SyncRecord>();

                    using (SqlCommand sqlCmd = new SqlCommand(sqlQuery, sql))
                    using (SqlDataReader reader = sqlCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Log complete row
                            string rowData = "";

                            System.Console.WriteLine("--------------------------------------------------");

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = reader.GetName(i);
                                object value = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i);

                                System.Console.WriteLine($"{columnName} : {value}");
                                Logger.Info($"{columnName} : {value}");
                            }
                            //for selected columns only
                            //Logger.Info($"Date: {reader["tml_date"]}, Coil: {reader["tml_coil_no"]}");

                            System.Console.WriteLine("--------------------------------------------------");

                            System.Console.WriteLine("Fetched Row → " + rowData);
                            Logger.Info("Fetched Row → " + rowData);

                            //data add to table
                            records.Add(new SyncRecord
                            {
                                TmlDate = Convert.ToDateTime(reader["tml_date"]),
                                TmlCoilNo = Convert.ToInt32(reader["tml_coil_no"])
                            });
                        }
                    } // Reader closed here

                    int recordCount = 0;

                    // Process safely
                    foreach (var record in records)
                    {
                        DateTime dateVal = record.TmlDate;
                        int coilVal = record.TmlCoilNo;

                        // Mark IN_PROGRESS
                        SqlCommand markCmd = new SqlCommand(
                            @"UPDATE T_MILL_L3L2
                      SET sync_status='IN_PROGRESS',
                        last_sync_time=SYSDATE
                      WHERE tml_date=@date AND tml_coil_no=@coil", sql);

                        markCmd.Parameters.AddWithValue("@date", dateVal);
                        markCmd.Parameters.AddWithValue("@coil", coilVal);
                        markCmd.ExecuteNonQuery();

                        // Insert into Oracle
                        OracleCommand oraCmd = new OracleCommand(
                            @"MERGE INTO T_MILL_L2L3 t
                            USING (SELECT :p_date AS tmll_date, :p_coil AS tmll_coil_number FROM dual) s
                            ON (t.tmll_date = s.tmll_date AND t.tmll_coil_number = s.tmll_coil_number)
                            WHEN NOT MATCHED THEN
                            INSERT (tmll_date, tmll_coil_number)
                            VALUES (:p_date, :p_coil)",
    ora);

                        oraCmd.Transaction = oraTrans;
                        oraCmd.BindByName = true;   // Add this

                        oraCmd.Parameters.Add(":p_date", dateVal);
                        oraCmd.Parameters.Add(":p_coil", coilVal);

                        oraCmd.ExecuteNonQuery();

                        // Mark SUCCESS
                        SqlCommand successCmd = new SqlCommand(
                            @"UPDATE T_MILL_L3L2
                      SET sync_status='SUCCESS',
                          last_sync_time=GETDATE()
                      WHERE tml_date=@date AND tml_coil_no=@coil", sql);

                        successCmd.Parameters.AddWithValue("@date", dateVal);
                        successCmd.Parameters.AddWithValue("@coil", coilVal);
                        successCmd.ExecuteNonQuery();

                        recordCount++;
                    }

                    oraTrans.Commit();

                    Logger.Info($"SQL → Oracle Records Processed: {recordCount}");
                    Logger.Info("SQL → Oracle Transaction Committed");
                }
                catch (Exception ex)
                {
                    oraTrans.Rollback();
                    Logger.Error("SQL → Oracle Transaction Rolled Back");
                    Logger.Error(ex);
                    throw;
                }
            }
        }

        public static void SyncOracleToSql(string sqlConn, string oracleConn)
        {
            Logger.Info("Starting Oracle → SQL Sync");
            // ADDED: Server & Table Information Logging
            Logger.Info("==============================================");
            Logger.Info("SYNC DIRECTION : ORACLE → SQL SERVER");
            Logger.Info($"SOURCE DB      : Oracle ({oracleConn})");
            Logger.Info($"DEST DB        : SQL Server ({sqlConn})");
            Logger.Info("SOURCE TABLE   : T_MILL_L3L2");
            Logger.Info("DEST TABLE     : T_MILL_L2L3");
            Logger.Info("==============================================");

            DateTime syncStartTime = DateTime.Now;   // 🔹 Start timer here

            using (OracleConnection ora = new OracleConnection(oracleConn))
            using (SqlConnection sql = new SqlConnection(sqlConn))
            {
                ora.Open();
                sql.Open();

                // CRASH RECOVERY: Reset stuck IN_PROGRESS rows older than 10 minutes
                OracleCommand resetStuck = new OracleCommand(
                    @"UPDATE T_MILL_L3L2
      SET sync_status = 'PENDING'
      WHERE sync_status = 'IN_PROGRESS'
      AND last_sync_time < SYSDATE - (10/1440)",
                    ora);

                int resetCount = resetStuck.ExecuteNonQuery();

                Logger.Info($"CRASH RECOVERY → Reset {resetCount} stuck IN_PROGRESS rows");

                //SqlTransaction sqlTrans = sql.BeginTransaction();

                try
                {
                    // Fetch only unsynced records
                    string oracleQuery = @"
                SELECT tml_date, tml_coil_no 
                FROM T_MILL_L3L2
                WHERE NVL(sync_status,'PENDING') <> 'SUCCESS'
                AND NVL(retry_count,0) < 3";

                    // Read all records first (Fix open DataReader issue)
                    var records = new System.Collections.Generic.List<MillSync.Core.Models.SyncRecord>();

                    using (OracleCommand oraCmd = new OracleCommand(oracleQuery, ora))
                    using (OracleDataReader reader = oraCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            records.Add(new MillSync.Core.Models.SyncRecord
                            {
                                TmlDate = Convert.ToDateTime(reader["tml_date"]),
                                TmlCoilNo = Convert.ToInt32(reader["tml_coil_no"])
                            });
                        }
                    } //Reader closed here

                    int recordCount = 0;


                    foreach (var record in records)
                    {
                        DateTime dateVal = record.TmlDate;
                        int coilVal = record.TmlCoilNo;

                        try
                        {
                            // Log Fetch
                            Logger.Info($"PROCESSING ROW → Date={dateVal} | Coil={coilVal}");

                            // Mark IN_PROGRESS
                            OracleCommand markInProgress = new OracleCommand(
                                @"UPDATE T_MILL_L3L2
              SET sync_status='IN_PROGRESS',
                last_sync_time=SYSDATE
              WHERE tml_date=:p_date AND tml_coil_no=:p_coil",
                                ora);

                            markInProgress.BindByName = true;
                            markInProgress.Parameters.Add("p_date", OracleDbType.Date).Value = dateVal;
                            markInProgress.Parameters.Add("p_coil", OracleDbType.Int32).Value = coilVal;
                            markInProgress.ExecuteNonQuery();

                            // Insert into SQL
                            /* SqlCommand insertCmd = new SqlCommand(
                                 @"IF NOT EXISTS (
                 SELECT 1 FROM T_MILL_L2L3
                 WHERE tmll_date=@date AND tmll_coil_number=@coil)
               INSERT INTO T_MILL_L2L3 (tmll_date, tmll_coil_number)
               VALUES (@date, @coil)",
                                 sql, sqlTrans);*/

                            using (SqlTransaction rowTrans = sql.BeginTransaction())
                            {
                                SqlCommand insertCmd = new SqlCommand(
                                    @"IF NOT EXISTS (
            SELECT 1 FROM T_MILL_L2L3
            WHERE tmll_date=@date AND tmll_coil_number=@coil)
          INSERT INTO T_MILL_L2L3 (tmll_date, tmll_coil_number)
          VALUES (@date, @coil)",
                                    sql, rowTrans);

                                insertCmd.Parameters.AddWithValue("@date", dateVal);
                                insertCmd.Parameters.AddWithValue("@coil", coilVal);

                                insertCmd.ExecuteNonQuery();

                                rowTrans.Commit();   // 🔹 Commit per row (Crash Safe)
                            }

                            //insertCmd.Parameters.AddWithValue("@date", dateVal);
                            //insertCmd.Parameters.AddWithValue("@coil", coilVal);
                            //insertCmd.ExecuteNonQuery();

                            // Mark SUCCESS
                            OracleCommand updateSuccess = new OracleCommand(
                                @"UPDATE T_MILL_L3L2
              SET sync_status='SUCCESS',
                  last_sync_time=SYSDATE,
                  error_message=NULL
              WHERE tml_date=:p_date AND tml_coil_no=:p_coil",
                                ora);

                            updateSuccess.BindByName = true;
                            updateSuccess.Parameters.Add("p_date", OracleDbType.Date).Value = dateVal;
                            updateSuccess.Parameters.Add("p_coil", OracleDbType.Int32).Value = coilVal;
                            updateSuccess.ExecuteNonQuery();

                            Logger.Info($"SUCCESS → Date={dateVal} | Coil={coilVal}");
                            recordCount++;   // ADDED: Count successful rows
                        }
                        catch (Exception rowEx)
                        {
                            Logger.Error($"FAILED ROW → Date={dateVal} | Coil={coilVal}");
                            Logger.Error(rowEx);

                            // Mark FAILED and store error
                            OracleCommand updateFailed = new OracleCommand(
                                @"UPDATE T_MILL_L3L2
              SET sync_status='FAILED',
                  error_message=:p_error,
                  retry_count = NVL(retry_count,0) + 1
              WHERE tml_date=:p_date AND tml_coil_no=:p_coil",
                                ora);

                            updateFailed.BindByName = true;
                            updateFailed.Parameters.Add("p_error", OracleDbType.Varchar2).Value = rowEx.Message;
                            updateFailed.Parameters.Add("p_date", OracleDbType.Date).Value = dateVal;
                            updateFailed.Parameters.Add("p_coil", OracleDbType.Int32).Value = coilVal;
                            updateFailed.ExecuteNonQuery();

                            // Continue to next row
                            continue;
                        }
                    }

                    //DateTime syncStartTime = DateTime.Now;   

                    //sqlTrans.Commit();

                    // Sync Summary
                    DateTime syncEndTime = DateTime.Now;

                    Logger.Info("==============================================");
                    
                    Logger.Info("SYNC SUMMARY");
                    Logger.Info($"Records Processed : {recordCount}");
                    Logger.Info($"Start Time        : {syncStartTime}");
                    Logger.Info($"End Time          : {syncEndTime}");
                    Logger.Info($"Duration (sec)    : {(syncEndTime - syncStartTime).TotalSeconds}");
                    Logger.Info("==============================================");

                    Logger.Info($"Oracle → SQL Records Processed: {recordCount}");
                    Logger.Info("Oracle → SQL Transaction Committed");
                }
                catch (Exception ex)
                {
                    //sqlTrans.Rollback();
                    Logger.Error("Oracle → SQL Transaction Rolled Back");
                    Logger.Error(ex);
                    throw;
                }
            }
        }
    }
}