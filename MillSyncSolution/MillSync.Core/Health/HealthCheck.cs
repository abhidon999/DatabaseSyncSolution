using System;
using System.Data.SqlClient;
using Oracle.ManagedDataAccess.Client;
using MillSync.Core.Logging;

namespace MillSync.Core.Health
{
    public static class HealthCheck
    {
        public static bool IsHealthy(string sqlConn, string oracleConn)
        {
            return CheckSql(sqlConn) && CheckOracle(oracleConn);
        }

        private static bool CheckSql(string sqlConn)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(sqlConn))
                {
                    Logger.Info("Opening SQL connection...");
                    con.Open();
                    Logger.Info("SQL connection successful.");
                }
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("SQL connection failed.");
                Logger.Error(ex);
                return false;
            }
        }

        private static bool CheckOracle(string oracleConn)
        {
            try
            {
                using (OracleConnection con = new OracleConnection(oracleConn))
                {
                    Logger.Info("Opening Oracle connection...");
                    con.Open();
                    Logger.Info("Oracle connection successful.");
                }
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("Oracle connection failed.");
                Logger.Error(ex);
                return false;
            }
        }
    }
}