using System.Text.Json;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public class YieldConfigManager
{
    
        private static readonly string ConfigPath = "Assets/YieldConfig.json";

        public static void Save(YieldModel config)
        {
            if (!Directory.Exists(Path.GetDirectoryName(ConfigPath)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath) ?? string.Empty);
            }
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }

        public static YieldModel Load()
        {
            if (!File.Exists(ConfigPath))
                return new YieldModel(); // 默认配置
            
            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<YieldModel>(json) ?? new YieldModel();
        }
}