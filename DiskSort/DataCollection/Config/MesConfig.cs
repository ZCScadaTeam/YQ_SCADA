namespace Scada.APP.DataCollection.Config;

/// <summary>
/// MES环境枚举
/// </summary>
public enum MesEnvironment
{
    /// <summary>
    /// 测试环境
    /// </summary>
    Test,

    /// <summary>
    /// 正式环境
    /// </summary>
    Production
}

/// <summary>
/// MES配置模型
/// </summary>
public class MesConfig
{
    /// <summary>
    /// 当前环境（Test=测试, Production=正式）
    /// </summary>
    public MesEnvironment CurrentEnvironment { get; set; } = MesEnvironment.Production;

    /// <summary>
    /// 测试环境IP
    /// </summary>
    public string TestIp { get; set; } = "10.187.40.41";

    /// <summary>
    /// 正式环境IP
    /// </summary>
    public string ProductionIp { get; set; } = "10.187.40.38";

    /// <summary>
    /// 端口
    /// </summary>
    public int Port { get; set; } = 8022;

    /// <summary>
    /// 报警上传接口路径
    /// </summary>
    public string AlarmUploadPath { get; set; } = "/maxwell-mes-ams/reportAlarmToMes";

    /// <summary>
    /// 状态上传接口路径
    /// </summary>
    public string StatusUploadPath { get; set; } = "/maxwell-mes-main/changeEqptStatus";

    /// <summary>
    /// 请求超时（毫秒）
    /// </summary>
    public int Timeout { get; set; } = 5000;

    /// <summary>
    /// 最大重试次数
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// 初始重试延迟（毫秒）
    /// </summary>
    public int RetryDelayMs { get; set; } = 1000;

    /// <summary>
    /// 最大重试延迟（毫秒）
    /// </summary>
    public int MaxRetryDelayMs { get; set; } = 30000;

    /// <summary>
    /// 是否启用MES上传
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 获取当前环境的完整报警上传URL
    /// </summary>
    public string GetAlarmUploadUrl()
    {
        var ip = CurrentEnvironment == MesEnvironment.Test ? TestIp : ProductionIp;
        return $"http://{ip}:{Port}{AlarmUploadPath}";
    }

    /// <summary>
    /// 获取当前环境的完整状态上传URL
    /// </summary>
    public string GetStatusUploadUrl()
    {
        var ip = CurrentEnvironment == MesEnvironment.Test ? TestIp : ProductionIp;
        return $"http://{ip}:{Port}{StatusUploadPath}";
    }

    /// <summary>
    /// 获取当前环境名称
    /// </summary>
    public string GetEnvironmentName()
    {
        return CurrentEnvironment == MesEnvironment.Test ? "测试环境" : "正式环境";
    }
}

/// <summary>
/// MES配置根对象
/// </summary>
public class MesConfigRoot
{
    public MesConfig MesConfig { get; set; } = new();
}
