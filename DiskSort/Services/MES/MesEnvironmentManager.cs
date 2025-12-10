using System.Text;
using DiskSortMachine.APP.Config;
using INET.Tools;
using System.Text.Json;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.MES;

/// <summary>
/// MES环境管理器
/// 负责MES环境的热切换
/// </summary>
public class MesEnvironmentManager
{
    private readonly AppLogger _logger;
    private readonly AutoPackageAppConfig _config;
    private readonly string _configFilePath;

    // 环境切换事件
    public event EventHandler<MesEnvironmentChangedEventArgs>? EnvironmentChanged;

    public MesEnvironmentManager(
        [Inject(Name = "@MES")] AppLogger logger,
        AutoPackageAppConfig config)
    {
        _logger = logger;
        _config = config;
        
        // 获取配置文件路径
        _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
            "Assets", "Configs", "AutoPackageConfig.json");
    }

    /// <summary>
    /// 获取当前环境
    /// </summary>
    public MesEnvironment CurrentEnvironment => 
        _config.Mes.UseTestEnvironment ? MesEnvironment.Test : MesEnvironment.Production;

    /// <summary>
    /// 获取当前环境URL
    /// </summary>
    public string CurrentUrl => _config.Mes.CurrentUrl;

    /// <summary>
    /// 获取正式环境URL
    /// </summary>
    public string ProductionUrl => _config.Mes.BaseUrl;

    /// <summary>
    /// 获取测试环境URL
    /// </summary>
    public string TestUrl => _config.Mes.TestUrl;

    /// <summary>
    /// 切换到指定环境
    /// </summary>
    public async Task<bool> SwitchEnvironmentAsync(MesEnvironment environment)
    {
        try
        {
            var oldEnvironment = CurrentEnvironment;
            var useTestEnv = environment == MesEnvironment.Test;

            if (_config.Mes.UseTestEnvironment == useTestEnv)
            {
                _logger.Info($"MES环境已经是{environment}，无需切换");
                return true;
            }

            _logger.Info($"开始切换MES环境: {oldEnvironment} -> {environment}");

            // 更新内存中的配置
            _config.Mes.UseTestEnvironment = useTestEnv;

            // 保存到配置文件
            await SaveConfigToFileAsync();

            _logger.Info($"MES环境切换成功: {environment} ({CurrentUrl})");

            // 触发环境切换事件
            OnEnvironmentChanged(new MesEnvironmentChangedEventArgs
            {
                OldEnvironment = oldEnvironment,
                NewEnvironment = environment,
                OldUrl = oldEnvironment == MesEnvironment.Test ? TestUrl : ProductionUrl,
                NewUrl = CurrentUrl
            });

            return true;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"切换MES环境失败: {environment}");
            return false;
        }
    }

    /// <summary>
    /// 切换到正式环境
    /// </summary>
    public Task<bool> SwitchToProductionAsync() => SwitchEnvironmentAsync(MesEnvironment.Production);

    /// <summary>
    /// 切换到测试环境
    /// </summary>
    public Task<bool> SwitchToTestAsync() => SwitchEnvironmentAsync(MesEnvironment.Test);

    /// <summary>
    /// 保存配置到文件
    /// </summary>
    private async Task SaveConfigToFileAsync()
    {
        try
        {
            // 读取现有配置文件
            var jsonString = await File.ReadAllTextAsync(_configFilePath);
            var jsonDoc = JsonDocument.Parse(jsonString);
            var root = jsonDoc.RootElement;

            // 创建新的JSON对象
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();

                // 复制所有现有属性
                foreach (var property in root.EnumerateObject())
                {
                    if (property.Name == "Mes")
                    {
                        // 更新Mes配置
                        writer.WritePropertyName("Mes");
                        writer.WriteStartObject();
                        writer.WriteString("BaseUrl", _config.Mes.BaseUrl);
                        writer.WriteString("TestUrl", _config.Mes.TestUrl);
                        writer.WriteBoolean("UseTestEnvironment", _config.Mes.UseTestEnvironment);
                        writer.WriteNumber("Timeout", _config.Mes.Timeout);
                        writer.WriteNumber("RetryCount", _config.Mes.RetryCount);
                        writer.WriteNumber("RetryDelay", _config.Mes.RetryDelay);
                        writer.WriteEndObject();
                    }
                    else
                    {
                        // 保持其他配置不变
                        property.WriteTo(writer);
                    }
                }

                writer.WriteEndObject();
            }

            // 写入文件
            var updatedJson = Encoding.UTF8.GetString(stream.ToArray());
            await File.WriteAllTextAsync(_configFilePath, updatedJson);

            _logger.Info("MES配置已保存到文件");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "保存MES配置到文件失败");
            throw;
        }
    }

    /// <summary>
    /// 触发环境切换事件
    /// </summary>
    private void OnEnvironmentChanged(MesEnvironmentChangedEventArgs e)
    {
        EnvironmentChanged?.Invoke(this, e);
    }
}

/// <summary>
/// MES环境枚举
/// </summary>
public enum MesEnvironment
{
    /// <summary>
    /// 正式环境
    /// </summary>
    Production,

    /// <summary>
    /// 测试环境
    /// </summary>
    Test
}

/// <summary>
/// MES环境切换事件参数
/// </summary>
public class MesEnvironmentChangedEventArgs : EventArgs
{
    public MesEnvironment OldEnvironment { get; set; }
    public MesEnvironment NewEnvironment { get; set; }
    public string OldUrl { get; set; } = string.Empty;
    public string NewUrl { get; set; } = string.Empty;
}
