using System.IO;
using Newtonsoft.Json;
using MillSync.Core.Models;

namespace MillSync.Core.Configuration
{
    public static class JsonConfigReader
    {
        public static JsonSyncRoot Load()
        {
            string json =
                File.ReadAllText(@"Config\sync-config.json");

            return JsonConvert
                .DeserializeObject<JsonSyncRoot>(json);
        }
    }
}