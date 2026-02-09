namespace DiskSortMachine.APP.DataCollection.Config;

/// <summary>
/// MES配置模型
/// </summary>
public class MesConfig
{
    /// <summary>
    /// MES服务器基础URL
    /// </summary>
    public string BaseUrl { get; set; } = "http://10.187.40.38:8022";

    /// <summary>
    /// 报警上传接口端点
    /// </summary>
    public string AlarmUploadEndpoint { get; set; } = "/maxwell-mes-ams/reportAlarmToMes";

    /// <summary>
    /// 状态上传接口端点
    /// </summary>
    public string StatusUploadEndpoint { get; set; } = "/maxwell-mes-main/changeEqptStatus";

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
}

/// <summary>
/// MES配置根对象
/// </summary>
public class MesConfigRoot
{
    public MesConfig MesConfig { get; set; } = new();
}
