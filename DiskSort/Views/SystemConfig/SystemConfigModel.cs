namespace DiskSortMachine.APP.Views.SystemConfig;

public class SystemConfigModel
{
    public string PlcIp { get; set; } = "192.168.0.100";
    public int PlcPort { get; set; } = 502;

    public bool IsScanEnabled { get; set; }

    public string ScannerType { get; set; } = "USB扫码枪";

    // 串口扫码枪配置
    public string SerialPortName { get; set; } = "COM1";
    public int BaudRate { get; set; } = 9600;

    // 网口扫码枪配置
    public string TcpScannerIp { get; set; } = "192.168.1.50";
    public int TcpScannerPort { get; set; } = 6000;
    public string TriggerCommand { get; set; } = "SCAN";
    public int RetryCount { get; set; } = 3;
    
    public bool IsPrintEnabled { get; set; }

    /// <summary>
    /// 螺丝枪 TCP 功能总开关（合并：条码发送 + 后台自动重连）。
    /// 关闭时：不发送条码、不后台重连、并主动断开连接。
    /// </summary>
    public bool ScrewGunTcpEnabled { get; set; } = true;

    /// <summary>工位1左枪：是否启用条码发送/重连。</summary>
    public bool Op10LeftGunEnabled { get; set; } = true;

    /// <summary>工位1右枪：是否启用条码发送/重连。</summary>
    public bool Op10RightGunEnabled { get; set; } = true;

    /// <summary>工位2枪：是否启用条码发送/重连。</summary>
    public bool Op20GunEnabled { get; set; } = true;

    /// <summary>螺丝枪后台重连轮询间隔（毫秒）。</summary>
    public int ScrewGunReconnectIntervalMs { get; set; } = 3000;

    public string Op10LeftGunIp { get; set; } = "127.0.0.1";
    public int Op10LeftGunPort { get; set; } = 9001;
    public string Op10RightGunIp { get; set; } = "127.0.0.1";
    public int Op10RightGunPort { get; set; } = 9002;
    public string Op20GunIp { get; set; } = "127.0.0.1";
    public int Op20GunPort { get; set; } = 9003;
    public int GunTcpConnectTimeoutMs { get; set; } = 2000;
    public int GunTcpSendTimeoutMs { get; set; } = 2000;
    
    /// <summary>
    /// 语言设置（语言代码，如 "zh-CN", "en-US", "th-TH", "ms-MY"）
    /// </summary>
    public string Language { get; set; } = "zh-CN";

}

public enum DeviceMode
{
    单头=1,
    双头=2,
    三头=3,
    四头=4,
    六头=6,
}
