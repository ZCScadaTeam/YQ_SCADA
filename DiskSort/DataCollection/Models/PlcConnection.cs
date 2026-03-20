using DiskSortMachine.APP.Services.Base;

namespace Scada.APP.DataCollection.Models;

/// <summary>
/// PLC连接模型
/// 封装单个PLC的连接信息和状态
/// </summary>
public class PlcConnection
{
    /// <summary>
    /// PLC名称（唯一标识）
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// PLC IP地址
    /// </summary>
    public string IpAddress { get; set; } = string.Empty;

    /// <summary>
    /// PLC端口
    /// </summary>
    public int Port { get; set; }

    /// <summary>
    /// PLC客户端实例
    /// </summary>
    public IPlcClient Client { get; set; } = null!;

    /// <summary>
    /// 是否在线
    /// </summary>
    public bool IsOnline { get; set; }

    /// <summary>
    /// 最后通信时间
    /// </summary>
    public DateTime LastCommunicationTime { get; set; }

    /// <summary>
    /// 重连尝试次数
    /// </summary>
    public int ReconnectAttempts { get; set; }

    /// <summary>
    /// 扫描间隔（毫秒）
    /// </summary>
    public int ScanInterval { get; set; } = 1000;

    /// <summary>
    /// 重连间隔（毫秒）
    /// </summary>
    public int ReconnectInterval { get; set; }

    /// <summary>
    /// 通信超时（毫秒）
    /// </summary>
    public int Timeout { get; set; }

    /// <summary>
    /// 报警配置文件路径
    /// </summary>
    public string AlarmConfigFile { get; set; } = string.Empty;

    /// <summary>
    /// 地址解析器名称（可选，默认使用AutoDetect）
    /// </summary>
    public string? AddressParser { get; set; }

    /// <summary>
    /// 结构化地址配置：DB块号（用于Structured解析器）
    /// </summary>
    public int? StructuredDbBlock { get; set; }

    /// <summary>
    /// 结构化地址配置：起始字节偏移（用于Structured解析器）
    /// </summary>
    public int? StructuredStartOffset { get; set; }

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 设备ID（用于MES上传，如果为空则使用Name）
    /// </summary>
    public string? DeviceId { get; set; }

    /// <summary>
    /// 制程编号（用于MES状态上报 procId）
    /// </summary>
    public string? ProcId { get; set; }

    /// <summary>
    /// 设备编号（用于MES状态上报 eqptId）
    /// </summary>
    public string? EqptId { get; set; }

    /// <summary>
    /// 设备状态读取地址（例如：DB2000.2456，对应int32l）
    /// </summary>
    public string? EqptStatAddress { get; set; }
}
