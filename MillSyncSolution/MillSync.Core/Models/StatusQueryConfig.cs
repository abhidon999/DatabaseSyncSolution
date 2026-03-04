using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MillSync.Core.Models
{
    public class StatusQueryConfig
    {
        public OracleQueries Oracle { get; set; }

        public SqlQueries Sql { get; set; }
    }

    public class OracleQueries
    {
        public string InProgress { get; set; }
        public string Success { get; set; }
        public string Failed { get; set; }
        public string Feedback { get; set; }
    }

    public class SqlQueries
    {
        public string InProgress { get; set; }
        public string Success { get; set; }
        public string Failed { get; set; }
        public string Feedback { get; set; }
    }
}