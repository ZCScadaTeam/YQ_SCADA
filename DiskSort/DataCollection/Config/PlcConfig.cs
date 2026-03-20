namespace Scada.APP.DataCollection.Config;

/// <summary>
/// PLC配置模型
/// </summary>
public class PlcConfig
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
    /// PLC端口（默认102）
    /// </summary>
    public int Port { get; set; } = 102;

    /// <summary>
    /// PLC类型（S1200, S1500等）
    /// </summary>
    public string PlcType { get; set; } = "S1200";

    /// <summary>
    /// 机架号
    /// </summary>
    public int Rack { get; set; } = 0;

    /// <summary>
    /// 插槽号
    /// </summary>
    public int Slot { get; set; } = 1;

    /// <summary>
    /// 扫描间隔（毫秒）
    /// </summary>
    public int ScanInterval { get; set; } = 200;

    /// <summary>
    /// 重连间隔（毫秒）
    /// </summary>
    public int ReconnectInterval { get; set; } = 5000;

    /// <summary>
    /// 通信超时（毫秒）
    /// </summary>
    public int Timeout { get; set; } = 3000;

    /// <summary>
    /// 报警配置文件路径
    /// </summary>
    public string AlarmConfigFile { get; set; } = string.Empty;

    /// <summary>
    /// 地址解析器类型（AutoDetect, Warehouse, FlowLine, Structured）
    /// </summary>
    public string? AddressParser { get; set; }

    /// <summary>
    /// 结构化地址解析器的DB块号（仅Structured解析器需要）
    /// </summary>
    public int? StructuredDbBlock { get; set; }

    /// <summary>
    /// 结构化地址解析器的起始字节偏移（仅Structured解析器需要）
    /// </summary>
    public int? StructuredStartOffset { get; set; }

    /// <summary>
    /// 是否启用此PLC
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 设备ID（用于MES上传）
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

/// <summary>
/// PLC配置根对象
/// </summary>
public class PlcConfigRoot
{
    public List<PlcConfig> PlcConfigs { get; set; } = new();
}
