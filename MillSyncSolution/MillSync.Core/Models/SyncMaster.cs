using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MillSync.Core.Models
{
    public class SyncMaster
    {
        public int Id { get; set; }
        public string SyncName { get; set; }

        public string SourceTable { get; set; }
        public string DestTable { get; set; }

        public string SyncDirection { get; set; }
        public string KeyColumn { get; set; }
    }
}
