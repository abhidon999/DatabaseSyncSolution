using System.Collections.Generic;
using System.Data.SqlClient;
using MillSync.Core.Models;

namespace MillSync.Core.Configuration
{
    public static class ConfigReader
    {
        public static List<SyncMaster> GetMasterConfigs(SqlConnection con)
        {
            var list = new List<SyncMaster>();

            SqlCommand cmd =
                new SqlCommand(
                "SELECT * FROM SYNC_MASTER_CONFIG WHERE IS_ACTIVE=1",
                con);

            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    list.Add(new SyncMaster
                    {
                        Id = (int)dr["ID"],
                        SyncName = dr["SYNC_NAME"].ToString(),
                        SourceTable = dr["SOURCE_TABLE"].ToString(),
                        DestTable = dr["DEST_TABLE"].ToString(),
                        KeyColumn = dr["KEY_COLUMN"].ToString(),
                        SyncDirection = dr["SYNC_DIRECTION"].ToString()
                    });
                }
            }

            return list;
        }

        public static List<ColumnMapping>
            GetColumnMappings(SqlConnection con, int masterId)
        {
            var list = new List<ColumnMapping>();

            SqlCommand cmd =
                new SqlCommand(
                "SELECT * FROM SYNC_COLUMN_CONFIG WHERE MASTER_ID=@id",
                con);

            cmd.Parameters.AddWithValue("@id", masterId);

            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    list.Add(new ColumnMapping
                    {
                        MasterId = masterId,
                        SourceColumn = dr["SOURCE_COLUMN"].ToString(),
                        DestColumn = dr["DEST_COLUMN"].ToString()
                    });
                }
            }

            return list;
        }
    }
}