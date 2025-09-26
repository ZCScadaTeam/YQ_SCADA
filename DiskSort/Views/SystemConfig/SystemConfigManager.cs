using System.Text.Json;

namespace DiskSortMachine.APP.Views.SystemConfig;

public static class SystemConfigManager
{
    private static readonly string ConfigPath = "SystemConfig.json";

    public static void Save(SystemConfigModel config)
    {
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
    }

    public static SystemConfigModel Load()
    {
        if (!File.Exists(ConfigPath))
            return new SystemConfigModel(); // 默认配置

        var json = File.ReadAllText(ConfigPath);
        return JsonSerializer.Deserialize<SystemConfigModel>(json) ?? new SystemConfigModel();
    }
}
