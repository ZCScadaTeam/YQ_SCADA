using System.Text.Json;
using DiskSortMachine.APP.Views.SystemConfig;

namespace DiskSortMachine.APP.Config;

/// <summary>
/// 配置加载器
/// </summary>
public static class ConfigLoader
{
    /// <summary>
    /// 从JSON文件加载配置
    /// </summary>
    public static AutoPackageAppConfig LoadFromFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine($"配置文件不存在: {filePath}，使用默认配置");
                return CreateDefaultConfig();
            }

            var json = File.ReadAllText(filePath);
            var config = JsonSerializer.Deserialize<AutoPackageAppConfig>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });

            return config ?? CreateDefaultConfig();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"加载配置文件失败: {ex.Message}，使用默认配置");
            return CreateDefaultConfig();
        }
    }

    /// <summary>
    /// 创建默认配置
    /// </summary>
    public static AutoPackageAppConfig CreateDefaultConfig()
    {
        return new AutoPackageAppConfig
        {
            PlcAddress = "192.168.180.42",
            PlcPort = 102,
            StationNum = 1,
            PlcCycleTime = 200,
            OPName = "自动收包机",
            
            AutoPlc = new PlcConnectionConfig
            {
                Name = "自动收包机PLC",
                IpAddress = "192.168.180.42",
                Port = 102,
                PlcType = "SiemensS7_1200",
                HeartbeatInterval = 1400,
                ReconnectAttempts = 99,
                ReconnectDelay = 1000
            },
            
            WePlc = new PlcConnectionConfig
            {
                Name = "WE包装线PLC",
                IpAddress = "192.168.180.20",
                Port = 102,
                PlcType = "SiemensS7_1200",
                HeartbeatInterval = 1400,
                ReconnectAttempts = 99,
                ReconnectDelay = 1000
            },
            
            Rfid1 = new RfidConnectionConfig
            {
                Name = "RFID读写器1",
                IpAddress = "192.168.180.204",
                Port = 502,
                SlaveId = 1,
                Timeout = 3000
            },
            
            Rfid2 = new RfidConnectionConfig
            {
                Name = "RFID读写器2",
                IpAddress = "192.168.180.202",
                Port = 502,
                SlaveId = 1,
                Timeout = 3000
            },
            
            Scanner = new ScannerConnectionConfig
            {
                Name = "德利捷扫码器",
                IpAddress = "192.168.180.47",
                Port = 102,
                RetryCount = 3,
                RetryDelay = 500,
                Timeout = 5000
            },
            
            Mes = new MesApiConfig
            {
                BaseUrl = "http://10.187.40.38:8022/maxwell-mes-wms",
                Timeout = 30000,
                RetryCount = 3,
                RetryDelay = 1000
            },
            
            Processing = new ProcessingConfig
            {
                MinProcessInterval = 1000,
                MaxQueueSize = 120,
                MaxRecordCount = 100,
                ScanRetryCount = 3,
                ScanRetryDelay = 1000
            }
        };
    }

    /// <summary>
    /// 保存配置到文件
    /// </summary>
    public static void SaveToFile(AutoPackageAppConfig config, string filePath)
    {
        try
        {
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(filePath, json);
            Console.WriteLine($"配置已保存到: {filePath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"保存配置文件失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 合并系统配置
    /// </summary>
    public static void MergeSystemConfig(AutoPackageAppConfig config, SystemConfigModel systemConfig)
    {
        if (systemConfig == null) return;

        // 更新PLC配置
        if (!string.IsNullOrEmpty(systemConfig.PlcIp))
        {
            config.PlcAddress = systemConfig.PlcIp;
            config.AutoPlc.IpAddress = systemConfig.PlcIp;
        }

        if (systemConfig.PlcPort > 0)
        {
            config.PlcPort = systemConfig.PlcPort;
            config.AutoPlc.Port = systemConfig.PlcPort;
        }

        Console.WriteLine($"已从系统配置更新PLC地址: {config.PlcAddress}:{config.PlcPort}");
    }
}
