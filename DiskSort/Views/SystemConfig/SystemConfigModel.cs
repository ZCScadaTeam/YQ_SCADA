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
