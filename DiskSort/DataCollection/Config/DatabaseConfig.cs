namespace DiskSortMachine.APP.DataCollection.Config;

/// <summary>
/// 数据库配置模型
/// </summary>
public class DatabaseConfig
{
    /// <summary>
    /// 数据库连接字符串
    /// </summary>
    public string ConnectionString { get; set; } = "Data Source=DataCollection.db";

    /// <summary>
    /// 是否启用自动迁移
    /// </summary>
    public bool EnableAutoMigration { get; set; } = true;

    /// <summary>
    /// 命令超时（秒）
    /// </summary>
    public int CommandTimeout { get; set; } = 30;

    /// <summary>
    /// 最大重试次数
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// 重试延迟（毫秒）
    /// </summary>
    public int RetryDelayMs { get; set; } = 500;
}

/// <summary>
/// 数据库配置根对象
/// </summary>
public class DatabaseConfigRoot
{
    public DatabaseConfig DatabaseConfig { get; set; } = new();
}
