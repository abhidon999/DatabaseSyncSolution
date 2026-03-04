using System.IO;
using Newtonsoft.Json;
using MillSync.Core.Models;

namespace MillSync.Core.Configuration
{
    public static class StatusQueryLoader
    {
        private static StatusQueryConfig _config;

        public static StatusQueryConfig Load()
        {
            if (_config != null)
                return _config;

            string path = @"Config\status-queries.json";

            string json = File.ReadAllText(path);

            _config = JsonConvert.DeserializeObject<StatusQueryConfig>(json);

            return _config;
        }
    }
}