namespace DiskSortMachine.APP.DataCollection.Config;

/// <summary>
/// 设备状态配置
/// </summary>
public class StatusConfig
{
    /// <summary>
    /// 状态上传间隔（毫秒）
    /// </summary>
    public int UploadInterval { get; set; } = 5000;

    /// <summary>
    /// 是否启用状态采集
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 状态配置文件路径
    /// </summary>
    public string StatusConfigFile { get; set; } = string.Empty;
}

/// <summary>
/// 状态配置根对象
/// </summary>
public class StatusConfigRoot
{
    public StatusConfig StatusConfig { get; set; } = new();
}
