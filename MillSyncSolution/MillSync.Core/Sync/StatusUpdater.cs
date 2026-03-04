using Oracle.ManagedDataAccess.Client;
using System.Data.SqlClient;
using MillSync.Core.Configuration;
using MillSync.Core.Logging;

namespace MillSync.Core.Sync
{
    public static class StatusUpdater
    {
        //-----------------------------------------------------
        // ORACLE STATUS UPDATES
        //-----------------------------------------------------

        public static void UpdateOracleInProgress(
            OracleConnection ora,
            string table,
            string key,
            object value)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Oracle.InProgress
                .Replace("{table}", table)
                .Replace("{key}", key);

            ExecuteOracle(ora, q, "k", value);
        }

        public static void UpdateOracleSuccess(
            OracleConnection ora,
            string table,
            string key,
            object value)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Oracle.Success
                .Replace("{table}", table)
                .Replace("{key}", key);

            ExecuteOracle(ora, q, "k", value);
        }

        public static void UpdateOracleFailed(
            OracleConnection ora,
            string table,
            string key,
            object value,
            string err)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Oracle.Failed
                .Replace("{table}", table)
                .Replace("{key}", key);

            using (OracleCommand cmd = new OracleCommand(q, ora))
            {
                cmd.BindByName = true;

                cmd.Parameters.Add("err", err);
                cmd.Parameters.Add("k", value);

                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateOracleFeedback(
            OracleConnection ora,
            string table,
            string key,
            object value)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Oracle.Feedback
                .Replace("{table}", table)
                .Replace("{key}", key);

            ExecuteOracle(ora, q, "key", value);
        }


        //-----------------------------------------------------
        // SQL STATUS UPDATES
        //-----------------------------------------------------

        public static void UpdateSqlInProgress(
            SqlConnection sql,
            string table,
            string key,
            object value)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Sql.InProgress
                .Replace("{table}", table)
                .Replace("{key}", key);

            ExecuteSql(sql, q, "@k", value);
        }

        public static void UpdateSqlSuccess(
            SqlConnection sql,
            string table,
            string key,
            object value)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Sql.Success
                .Replace("{table}", table)
                .Replace("{key}", key);

            ExecuteSql(sql, q, "@k", value);
        }

        public static void UpdateSqlFailed(
            SqlConnection sql,
            string table,
            string key,
            object value,
            string err)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Sql.Failed
                .Replace("{table}", table)
                .Replace("{key}", key);

            using (SqlCommand cmd = new SqlCommand(q, sql))
            {
                cmd.Parameters.AddWithValue("@err", err);
                cmd.Parameters.AddWithValue("@k", value);

                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateSqlFeedback(
            SqlConnection sql,
            string table,
            string key,
            object value)
        {
            var cfg = StatusQueryLoader.Load();

            string q = cfg.Sql.Feedback
                .Replace("{table}", table)
                .Replace("{key}", key);

            ExecuteSql(sql, q, "@key", value);
        }


        //-----------------------------------------------------
        // COMMON EXECUTION HELPERS
        //-----------------------------------------------------

        private static void ExecuteOracle(
            OracleConnection conn,
            string query,
            string param,
            object value)
        {
            using (OracleCommand cmd = new OracleCommand(query, conn))
            {
                cmd.BindByName = true;
                cmd.Parameters.Add(param, value);

                cmd.ExecuteNonQuery();
            }
        }

        private static void ExecuteSql(
            SqlConnection conn,
            string query,
            string param,
            object value)
        {
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue(param, value);

                cmd.ExecuteNonQuery();
            }
        }
    }
}