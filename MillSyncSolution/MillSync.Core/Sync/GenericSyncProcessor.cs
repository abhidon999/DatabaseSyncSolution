using System;
using System.Linq;
using System.Data.SqlClient;
using Oracle.ManagedDataAccess.Client;
using MillSync.Core.Configuration;
using MillSync.Core.Models;
using MillSync.Core.Logging;
using System.Collections.Generic;

namespace MillSync.Core.Sync
{
    public static class GenericSyncProcessor
    {
        public static void Process(
            SyncMaster master,
            string sqlConn,
            string oracleConn)
        {
            Logger.Info($"SYNC STARTED : {master.SyncName}");

            using (var sql = new SqlConnection(sqlConn))
            using (var ora = new OracleConnection(oracleConn))
            {
                sql.Open();
                ora.Open();

                var mappings =
                    ConfigReader.GetColumnMappings(sql, master.Id);

                string sourceCols =
                    string.Join(",", mappings.Select(x => x.SourceColumn));

                string destCols =
                    string.Join(",", mappings.Select(x => x.DestColumn));

               
              
                // ORACLE to SQL
                if (master.SyncDirection == "ORA_TO_SQL")
                {
                    OracleCommand cmd =
                        new OracleCommand(
                        $"SELECT {sourceCols} FROM {master.SourceTable}",
                        ora);

                 
                    // LOAD DATA INTO MEMORY
                    var rows =
                        new System.Collections.Generic
                        .List<System.Collections.Generic.Dictionary<string, object>>();

                    using (OracleDataReader reader =
                        cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var row =
                                new System.Collections.Generic
                                .Dictionary<string, object>();

                            foreach (var m in mappings)
                                row[m.SourceColumn] =
                                    reader[m.SourceColumn];

                            row["KEY"] =
                                reader[master.KeyColumn];

                            rows.Add(row);
                        }
                    }
                    //Oracle Reader CLOSED HERE


                   
                    // STEP 2 : SAFE PROCESSING
                    foreach (var row in rows)
                    {
                        var keyVal = row["KEY"];

                        try
                        {


                            // MARK IN_PROGRESS
                            StatusUpdater.UpdateOracleInProgress(
                                ora,
                                master.SourceTable,
                                master.KeyColumn,
                                keyVal);

                            

                            // INSERT INTO SQL
                            string insert = $@"IF NOT EXISTS(SELECT 1 FROM {master.DestTable}
                                                                WHERE {master.KeyColumn}=@key)
                                                                INSERT INTO {master.DestTable} ({destCols})
                                                                VALUES({string.Join(",", mappings.Select(x => "@" + x.DestColumn))})";

                            SqlCommand sqlInsert =
                                new SqlCommand(insert, sql);

                            foreach (var m in mappings)
                                sqlInsert.Parameters.AddWithValue(
                                    "@" + m.DestColumn,
                                    row[m.SourceColumn]);

                            sqlInsert.Parameters.AddWithValue(
                                "@key", keyVal);

                            sqlInsert.ExecuteNonQuery();
                            
                            // SUCCESS UPDATE
                            StatusUpdater.UpdateOracleSuccess(
                                ora,
                                master.SourceTable,
                                master.KeyColumn,
                                keyVal);

                            // UPDATE DESTINATION FEEDBACK
                            StatusUpdater.UpdateSqlFeedback(
                                sql,
                                master.DestTable,
                                master.KeyColumn,
                                keyVal);

                            Logger.Info($"ORA→SQL SUCCESS : {keyVal}");
                        }
                        catch (Exception ex)
                        {

                            // FAILED UPDATE
                            StatusUpdater.UpdateOracleFailed(
                                ora,
                                master.SourceTable,
                                master.KeyColumn,
                                keyVal,
                                ex.Message);

                            Logger.Error($"ORA→SQL FAILED : {keyVal}");
                            Logger.Error(ex);
                        }
                    }
                }

                
                // SQL → ORACLE
                else
                {
                    SqlCommand cmd =
    new SqlCommand(
    $"SELECT {sourceCols} FROM {master.SourceTable}",
    sql);

                    
                    // STEP 1: LOAD DATA INTO MEMORY
                    var rows = new List<Dictionary<string, object>>();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var row = new Dictionary<string, object>();

                            foreach (var m in mappings)
                                row[m.SourceColumn] = reader[m.SourceColumn];

                            row["KEY"] = reader[master.KeyColumn];

                            rows.Add(row);
                        }
                    }
                    

                    
                    // STEP 2: SAFE PROCESSING
                    foreach (var row in rows)
                    {
                        var keyVal = row["KEY"];

                        try
                        {
                            StatusUpdater.UpdateSqlInProgress(
                                sql,
                                master.SourceTable,
                                master.KeyColumn,
                                keyVal);

                            

                            string merge =
                    $@"MERGE INTO {master.DestTable} t
                                    USING (SELECT :key AS {master.KeyColumn} FROM dual)s
                                    ON(t.{master.KeyColumn}=s.{master.KeyColumn})
                                    WHEN NOT MATCHED THEN
                                    INSERT({destCols})
                                    VALUES({string.Join(",", mappings.Select(x => ":" + x.DestColumn))})";

                            OracleCommand oraCmd =
                                new OracleCommand(merge, ora);

                            oraCmd.BindByName = true;

                            foreach (var m in mappings)
                                oraCmd.Parameters.Add(
                                    m.DestColumn,
                                    row[m.SourceColumn]);

                            oraCmd.Parameters.Add("key", keyVal);

                            oraCmd.ExecuteNonQuery();

                            StatusUpdater.UpdateSqlSuccess(
                                sql,
                                master.SourceTable,
                                master.KeyColumn,
                                keyVal);

                            // UPDATE DESTINATION FEEDBACK
                            StatusUpdater.UpdateOracleFeedback(
                                ora,
                                master.DestTable,
                                master.KeyColumn,
                                keyVal);

                            Logger.Info($"SQL→ORA SUCCESS : {keyVal}");
                        }
                        catch (Exception ex)
                        {
                            StatusUpdater.UpdateSqlFailed(
                                sql,
                                master.SourceTable,
                                master.KeyColumn,
                                keyVal,
                                ex.Message);

                            Logger.Error(ex);
                        }
                    }
                }

                Logger.Info($"SYNC COMPLETED : {master.SyncName}");
            }
        }
    }
}