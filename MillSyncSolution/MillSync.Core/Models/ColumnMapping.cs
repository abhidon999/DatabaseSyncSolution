using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MillSync.Core.Models
{
    public class ColumnMapping
    {
        public int MasterId { get; set; }
        public string SourceColumn { get; set; }
        public string DestColumn { get; set; }
    }
}
