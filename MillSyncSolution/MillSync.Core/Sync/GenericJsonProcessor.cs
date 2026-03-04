using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Oracle.ManagedDataAccess.Client;
using MillSync.Core.Models;
using MillSync.Core.Logging;

namespace MillSync.Core.Sync
{
    public static class GenericJsonProcessor
    {
        public static void Process(
            JsonSyncTable table,
            string sqlConn,
            string oracleConn)
        {
            Logger.Info($"SYNC STARTED : {table.SyncName}");

            using (SqlConnection sql = new SqlConnection(sqlConn))
            using (OracleConnection ora = new OracleConnection(oracleConn))
            {
                sql.Open();
                ora.Open();

                //--------------------------------------------------
                // ORACLE to SQL
                //--------------------------------------------------
                if (table.Direction == "ORA_TO_SQL")
                {
                    var rows = LoadOracleRows(table, ora);

                    foreach (var row in rows)
                    {
                        var keyVal = row[table.KeyColumn];

                        try
                        {
                            StatusUpdater.UpdateOracleInProgress(ora, table.SourceTable, table.KeyColumn, keyVal);

                            SqlCommand insert =
                                new SqlCommand(table.InsertQuery, sql);

                            foreach (var col in row)
                                insert.Parameters.AddWithValue(
                                    "@" + col.Key, col.Value);

                            insert.ExecuteNonQuery();

                            StatusUpdater.UpdateOracleSuccess(ora, table.SourceTable, table.KeyColumn, keyVal);

                            StatusUpdater.UpdateSqlFeedback(sql, table.DestinationTable, table.KeyColumn, keyVal);

                            Logger.Info($"ORA→SQL SUCCESS : {keyVal}");
                        }
                        catch (Exception ex)
                        {
                            StatusUpdater.UpdateOracleFailed(ora, table.SourceTable, table.KeyColumn, keyVal, ex.Message);

                            Logger.Error($"ORA→SQL FAILED : {keyVal}");
                            Logger.Error(ex);
                        }
                    }
                }

                //--------------------------------------------------
                // SQL to ORACLE
                //--------------------------------------------------
                else if (table.Direction == "SQL_TO_ORA")
                {
                    var rows = LoadSqlRows(table, sql);

                    foreach (var row in rows)
                    {
                        var keyVal = row[table.KeyColumn];

                        try
                        {
                            StatusUpdater.UpdateSqlInProgress(sql, table.SourceTable, table.KeyColumn, keyVal);

                            OracleCommand merge =
                                new OracleCommand(table.MergeQuery, ora);

                            merge.BindByName = true;

                            foreach (var col in row)
                                merge.Parameters.Add(col.Key, col.Value);

                            merge.ExecuteNonQuery();

                            StatusUpdater.UpdateSqlSuccess(sql, table.SourceTable, table.KeyColumn, keyVal);

                            StatusUpdater.UpdateOracleFeedback(ora, table.DestinationTable, table.KeyColumn, keyVal);

                            Logger.Info($"SQL→ORA SUCCESS : {keyVal}");
                        }
                        catch (Exception ex)
                        {
                            StatusUpdater.UpdateSqlFailed(sql, table.SourceTable, table.KeyColumn, keyVal, ex.Message);

                            Logger.Error($"SQL→ORA FAILED : {keyVal}");
                            Logger.Error(ex);
                        }
                    }
                }

                Logger.Info($"SYNC COMPLETED : {table.SyncName}");
            }
        }

        //--------------------------------------------------
        // LOAD ORACLE ROWS
        //--------------------------------------------------
        private static List<Dictionary<string, object>>
            LoadOracleRows(JsonSyncTable table, OracleConnection ora)
        {
            var rows = new List<Dictionary<string, object>>();

            OracleCommand cmd =
                new OracleCommand(table.SelectQuery, ora);

            using (OracleDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < reader.FieldCount; i++)
                        row[reader.GetName(i)] =
                            reader.GetValue(i);

                    rows.Add(row);
                }
            }

            return rows;
        }

        //--------------------------------------------------
        // LOAD SQL ROWS
        //--------------------------------------------------
        private static List<Dictionary<string, object>>
            LoadSqlRows(JsonSyncTable table, SqlConnection sql)
        {
            var rows = new List<Dictionary<string, object>>();

            SqlCommand cmd =
                new SqlCommand(table.SelectQuery, sql);

            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var row = new Dictionary<string, object>();

                    for (int i = 0; i < reader.FieldCount; i++)
                        row[reader.GetName(i)] =
                            reader.GetValue(i);

                    rows.Add(row);
                }
            }

            return rows;
        }
    }
}