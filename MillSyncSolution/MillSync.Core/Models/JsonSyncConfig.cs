using System.Collections.Generic;

namespace MillSync.Core.Models
{
    public class JsonSyncRoot
    {
        public List<JsonSyncTable> SyncTables { get; set; }
    }

    public class JsonSyncTable
    {
        public string SyncName { get; set; }
        public string Direction { get; set; }
        public string SourceTable { get; set; }
        public string DestinationTable { get; set; }
        public string KeyColumn { get; set; }

        public string SelectQuery { get; set; }
        public string InsertQuery { get; set; }
        public string MergeQuery { get; set; }
    }
}