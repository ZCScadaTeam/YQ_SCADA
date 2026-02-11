using System.Text.Json;
using System.Text.Json.Serialization;
using INET.Tools;
using Scada.APP.DataCollection.Config;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Config;

/// <summary>
/// MesEnvironment枚举的自定义JSON转换器
/// 支持字符串和数字两种格式
/// </summary>
public class MesEnvironmentConverter : JsonConverter<MesEnvironment>
{
    public override MesEnvironment Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (Enum.TryParse<MesEnvironment>(stringValue, true, out var result))
            {
                return result;
            }
        }
        else if (reader.TokenType == JsonTokenType.Number)
        {
            var intValue = reader.GetInt32();
            if (Enum.IsDefined(typeof(MesEnvironment), intValue))
            {
                return (MesEnvironment)intValue;
            }
        }
        
        // 默认返回Production
        return MesEnvironment.Production;
    }

    public override void Write(Utf8JsonWriter writer, MesEnvironment value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue((int)value);
    }
}

/// <summary>
/// 数据采集平台配置加载器
/// </summary>
public class DataCollectionConfigLoader
{
    private readonly AppLogger _logger;
    private readonly string _configBasePath;

    public DataCollectionConfigLoader(
        [Inject(Name = "DataCollectionConfigLoader")] AppLogger logger)
    {
        _logger = logger;
        _configBasePath = Path.Combine(Environment.CurrentDirectory, "Assets", "Configs", "DataCollection");
    }

    /// <summary>
    /// 加载PLC配置
    /// </summary>
    public PlcConfigRoot LoadPlcConfig()
    {
        var configPath = Path.Combine(_configBasePath, "PlcConfig.json");
        return LoadConfig<PlcConfigRoot>(configPath, "PLC配置");
    }

    /// <summary>
    /// 加载MES配置
    /// </summary>
    public MesConfigRoot LoadMesConfig()
    {
        var configPath = Path.Combine(_configBasePath, "MesConfig.json");
        return LoadConfig<MesConfigRoot>(configPath, "MES配置");
    }

    /// <summary>
    /// 加载数据库配置
    /// </summary>
    public DatabaseConfigRoot LoadDatabaseConfig()
    {
        var configPath = Path.Combine(_configBasePath, "DatabaseConfig.json");
        return LoadConfig<DatabaseConfigRoot>(configPath, "数据库配置");
    }

    /// <summary>
    /// 加载状态配置
    /// </summary>
    public StatusConfigRoot LoadStatusConfig()
    {
        var configPath = Path.Combine(_configBasePath, "StatusConfig.json");
        return LoadConfig<StatusConfigRoot>(configPath, "状态配置");
    }

    /// <summary>
    /// 通用配置加载方法
    /// </summary>
    private T LoadConfig<T>(string filePath, string configName) where T : new()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                _logger.Warn($"{configName}文件不存在: {filePath}，使用默认配置");
                return new T();
            }

            _logger.Info($"开始加载{configName}: {filePath}");
            
            var jsonContent = File.ReadAllText(filePath);
            _logger.Info($"{configName}文件内容长度: {jsonContent.Length} 字符");
            _logger.Info($"{configName}文件内容: {jsonContent}");
            
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };
            
            // 为所有配置添加MesEnvironment转换器（因为MesConfig可能嵌套在任何配置中）
            options.Converters.Add(new MesEnvironmentConverter());
            
            var config = JsonSerializer.Deserialize<T>(jsonContent, options);

            if (config == null)
            {
                _logger.Warn($"{configName}反序列化结果为null，使用默认配置");
                return new T();
            }

            _logger.Info($"{configName}加载成功: {filePath}");
            return config;
        }
        catch (JsonException jsonEx)
        {
            _logger.Error($"加载{configName}失败 - JSON解析错误: {filePath}");
            _logger.Error($"错误详情: {jsonEx.Message}");
            _logger.Error($"错误位置: Line {jsonEx.LineNumber}, Position {jsonEx.BytePositionInLine}");
            _logger.Error($"堆栈跟踪: {jsonEx.StackTrace}");
            return new T();
        }
        catch (Exception ex)
        {
            _logger.Error($"加载{configName}失败: {filePath}");
            _logger.Error($"错误类型: {ex.GetType().Name}");
            _logger.Error($"错误消息: {ex.Message}");
            _logger.Error($"堆栈跟踪: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                _logger.Error($"内部异常: {ex.InnerException.Message}");
            }
            return new T();
        }
    }

    /// <summary>
    /// 验证PLC配置
    /// </summary>
    public ValidationResult ValidatePlcConfig(PlcConfigRoot config)
    {
        var errors = new List<string>();

        if (config.PlcConfigs == null || config.PlcConfigs.Count == 0)
        {
            errors.Add("PLC配置列表为空");
            return new ValidationResult { IsValid = false, Errors = errors };
        }

        foreach (var plc in config.PlcConfigs)
        {
            if (string.IsNullOrWhiteSpace(plc.Name))
                errors.Add($"PLC名称不能为空");

            if (string.IsNullOrWhiteSpace(plc.IpAddress))
                errors.Add($"PLC [{plc.Name}] IP地址不能为空");

            if (plc.Port <= 0 || plc.Port > 65535)
                errors.Add($"PLC [{plc.Name}] 端口号无效: {plc.Port}");

            if (plc.ScanInterval < 100)
                errors.Add($"PLC [{plc.Name}] 扫描间隔过小: {plc.ScanInterval}ms");

            if (plc.Timeout < 1000)
                errors.Add($"PLC [{plc.Name}] 超时时间过小: {plc.Timeout}ms");
        }

        // 检查重复名称
        var duplicateNames = config.PlcConfigs
            .GroupBy(p => p.Name)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        foreach (var name in duplicateNames)
        {
            errors.Add($"PLC名称重复: {name}");
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }

    /// <summary>
    /// 验证MES配置
    /// </summary>
    public ValidationResult ValidateMesConfig(MesConfigRoot config)
    {
        var errors = new List<string>();

        if (config.MesConfig.Enabled)
        {

            if (config.MesConfig.Timeout < 1000)
                errors.Add($"MES超时时间过小: {config.MesConfig.Timeout}ms");

            if (config.MesConfig.MaxRetries < 0)
                errors.Add($"MES最大重试次数无效: {config.MesConfig.MaxRetries}");
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }

    /// <summary>
    /// 验证数据库配置
    /// </summary>
    public ValidationResult ValidateDatabaseConfig(DatabaseConfigRoot config)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(config.DatabaseConfig.ConnectionString))
            errors.Add("数据库连接字符串不能为空");

        if (config.DatabaseConfig.CommandTimeout < 1)
            errors.Add($"数据库命令超时时间无效: {config.DatabaseConfig.CommandTimeout}秒");

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }
}

/// <summary>
/// 配置验证结果
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();

    public override string ToString()
    {
        if (IsValid)
            return "配置验证通过";

        return $"配置验证失败:\n{string.Join("\n", Errors)}";
    }
}
