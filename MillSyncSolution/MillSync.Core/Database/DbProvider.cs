using System.Data.SqlClient;
using Oracle.ManagedDataAccess.Client;

namespace MillSync.Core.Database
{
    public static class DbProvider
    {
        public static SqlConnection GetSql(string conn)
        {
            return new SqlConnection(conn);
        }

        public static OracleConnection GetOracle(string conn)
        {
            return new OracleConnection(conn);
        }
    }
}