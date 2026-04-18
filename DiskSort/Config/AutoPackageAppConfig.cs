using AppZC.MgnDu.Core.Models.Cfg;

namespace DiskSortMachine.APP.Config;

/// <summary>
/// 自动收包机应用配置
/// </summary>
public class AutoPackageAppConfig : AppConfig
{
    /// <summary>
    /// WE包装线PLC配置
    /// </summary>
    public PlcConnectionConfig WePlc { get; set; } = new();
    
    /// <summary>
    /// 自动收包机PLC配置
    /// </summary>
    public PlcConnectionConfig AutoPlc { get; set; } = new();
    
    /// <summary>
    /// RFID1配置
    /// </summary>
    public RfidConnectionConfig Rfid1 { get; set; } = new();
    
    /// <summary>
    /// RFID2配置
    /// </summary>
    public RfidConnectionConfig Rfid2 { get; set; } = new();
    
    /// <summary>
    /// 扫码器配置
    /// </summary>
    public ScannerConnectionConfig Scanner { get; set; } = new();
    
    /// <summary>
    /// MES配置
    /// </summary>
    public MesApiConfig Mes { get; set; } = new();
    
    /// <summary>
    /// 处理配置
    /// </summary>
    public ProcessingConfig Processing { get; set; } = new();

    /// <summary>
    /// 螺丝枪CSV数据配置
    /// </summary>
    public ScrewDataConfig ScrewData { get; set; } = new();
    
    public override string OPName { get; set; } = "自动收包机";
}

/// <summary>
/// 螺丝枪CSV数据配置
/// </summary>
public class ScrewDataConfig
{
    /// <summary>
    /// 工位1-左枪 CSV目录
    /// </summary>
    public string Op10LeftCsvPath { get; set; } = string.Empty;

    /// <summary>
    /// 工位1-右枪 CSV目录
    /// </summary>
    public string Op10RightCsvPath { get; set; } = string.Empty;

    /// <summary>
    /// 工位2 CSV目录
    /// </summary>
    public string Op20CsvPath { get; set; } = string.Empty;

    /// <summary>工位1 左工位配方：打螺丝颗数</summary>
    public int Op10LeftScrewCount { get; set; } = 2;

    /// <summary>工位1 右工位配方：打螺丝颗数</summary>
    public int Op10RightScrewCount { get; set; } = 2;

    /// <summary>工位2 配方：打螺丝颗数</summary>
    public int Op20ScrewCount { get; set; } = 10;

    /// <summary>工位3 上载/流程完成后是否自动触发一次标签打印（可界面关闭）。</summary>
    public bool Op30AutoPrintAfterComplete { get; set; }

    /// <summary>工位1左螺丝枪 TCP 地址。</summary>
    public string Op10LeftGunIp { get; set; } = "127.0.0.1";

    /// <summary>工位1左螺丝枪 TCP 端口。</summary>
    public int Op10LeftGunPort { get; set; } = 9001;

    /// <summary>工位1右螺丝枪 TCP 地址。</summary>
    public string Op10RightGunIp { get; set; } = "127.0.0.1";

    /// <summary>工位1右螺丝枪 TCP 端口。</summary>
    public int Op10RightGunPort { get; set; } = 9002;

    /// <summary>工位2螺丝枪 TCP 地址。</summary>
    public string Op20GunIp { get; set; } = "127.0.0.1";

    /// <summary>工位2螺丝枪 TCP 端口。</summary>
    public int Op20GunPort { get; set; } = 9003;

    /// <summary>螺丝枪 TCP 连接超时（毫秒）。</summary>
    public int GunTcpConnectTimeoutMs { get; set; } = 2000;

    /// <summary>螺丝枪 TCP 发送超时（毫秒）。</summary>
    public int GunTcpSendTimeoutMs { get; set; } = 2000;

    /// <summary>螺丝枪 TCP 断线后重连间隔（毫秒）。</summary>
    public int GunTcpReconnectDelayMs { get; set; } = 500;
}

/// <summary>
/// PLC连接配置
/// </summary>
public class PlcConnectionConfig
{
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 102;
    public string PlcType { get; set; } = "S1200";
    public int HeartbeatInterval { get; set; } = 1400;
    public int ReconnectAttempts { get; set; } = 99;
    public int ReconnectDelay { get; set; } = 1000;
}

/// <summary>
/// RFID连接配置
/// </summary>
public class RfidConnectionConfig
{
    public string Name { get; set; } = string.Empty;
    public string IpAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 502;
    public int SlaveId { get; set; } = 1;
    public int Timeout { get; set; } = 3000;
}

/// <summary>
/// 扫码器连接配置
/// </summary>
public class ScannerConnectionConfig
{
    public string Name { get; set; } = "德利捷扫码器";
    public string IpAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 102;
    public int RetryCount { get; set; } = 3;
    public int RetryDelay { get; set; } = 500;
    public int Timeout { get; set; } = 5000;
}

/// <summary>
/// MES API配置
/// </summary>
public class MesApiConfig
{
    /// <summary>
    /// 正式环境URL
    /// </summary>
    public string BaseUrl { get; set; } = "http://10.187.40.38:8022/maxwell-mes-wms";
    
    /// <summary>
    /// 测试环境URL
    /// </summary>
    public string TestUrl { get; set; } = "http://10.187.40.41:8839/maxwell-mes-wms";
    
    /// <summary>
    /// 是否使用测试环境（true=测试环境, false=正式环境）
    /// </summary>
    public bool UseTestEnvironment { get; set; } = false;
    
    public int Timeout { get; set; } = 30000;
    public int RetryCount { get; set; } = 3;
    public int RetryDelay { get; set; } = 1000;
    
    /// <summary>
    /// 获取当前激活的URL（根据UseTestEnvironment自动选择）
    /// </summary>
    public string CurrentUrl => UseTestEnvironment ? TestUrl : BaseUrl;
    
    public string AutoSendPrintUrl => $"{CurrentUrl}/YFPrint/autoSendPrint";
    public string PacketPrintResultUrl => $"{CurrentUrl}/autoPackage/packetPrintResult";
    public string AutoPackLineInterceptionUrl => $"{CurrentUrl}/oqc/autoPackLineInterception";
}

/// <summary>
/// 处理配置
/// </summary>
public class ProcessingConfig
{
    /// <summary>
    /// 最小处理间隔（毫秒）
    /// </summary>
    public int MinProcessInterval { get; set; } = 1000;
    
    /// <summary>
    /// 最大队列大小
    /// </summary>
    public int MaxQueueSize { get; set; } = 120;
    
    /// <summary>
    /// 最大记录数
    /// </summary>
    public int MaxRecordCount { get; set; } = 100;
    
    /// <summary>
    /// 扫码重试次数
    /// </summary>
    public int ScanRetryCount { get; set; } = 3;
    
    /// <summary>
    /// 扫码重试延迟（毫秒）
    /// </summary>
    public int ScanRetryDelay { get; set; } = 500;
}
