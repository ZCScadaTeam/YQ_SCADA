using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Views.Dialogs;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.SystemConfig;

public partial class SystemConfigViewModel : ViewModelBase
{
    // 通讯配置
    [ObservableProperty] private string plcIp = "192.168.0.100";
    [ObservableProperty] private int plcPort = 502;

    // 扫码配置
    [ObservableProperty] private bool isScanEnabled;
    [ObservableProperty] private List<string> scannerTypeList = new() { "USB扫码枪", "串口扫码枪", "网口扫码枪" };
    [ObservableProperty] private string selectedScannerType;

    // 串口扫码配置
    [ObservableProperty] private string serialPortName = "COM3";
    [ObservableProperty] private int baudRate = 9600;

    // 网口扫码配置
    [ObservableProperty] private string tcpScannerIp = "192.168.1.50";
    [ObservableProperty] private int tcpScannerPort = 6000;
    [ObservableProperty] private string triggerCommand = "SCAN";
    [ObservableProperty] private int retryCount = 3;
    
    [ObservableProperty] private DeviceMode workMode =SystemConfig.DeviceMode.四头;

    [ObservableProperty] private List<DeviceMode> deviceModes;
    
    [ObservableProperty] private bool isPrintEnabled = true;
    
    [ObservableProperty]
    private CodeMode _currentMode;
    
    public bool IsCodingSelected
    {
        get => CurrentMode == CodeMode.Printing;
        set
        {
            if (value) CurrentMode = CodeMode.Printing;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsScanningSelected));
        }
    }

    public bool IsScanningSelected
    {
        get => CurrentMode == CodeMode.Scanning;
        set
        {
            if (value) CurrentMode = CodeMode.Scanning;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCodingSelected));
        }
    }
    

    partial void OnSelectedScannerTypeChanged(string value)
    {
        OnPropertyChanged(nameof(IsSerialScanner));
        OnPropertyChanged(nameof(IsTcpScanner));
    }

    public bool IsSerialScanner => SelectedScannerType == "串口扫码枪";
    public bool IsTcpScanner => SelectedScannerType == "网口扫码枪";

    
    private readonly AppLogger _logger;

    public SystemConfigViewModel()
    {
        LoadConfig(); // ✅ 加载配置文件
        deviceModes = Enum.GetValues(typeof(DeviceMode)).Cast<DeviceMode>().ToList();
    }
    
    public SystemConfigViewModel(
      [Inject(Name = "SystemConfigViewModel")]  AppLogger logger)
    {
        _logger = logger;
        LoadConfig(); // ✅ 加载配置文件
        deviceModes = Enum.GetValues(typeof(DeviceMode)).Cast<DeviceMode>().ToList();
    }
    
    public void LoadConfig()
    {
        var config = SystemConfigManager.Load();
        PlcIp = config.PlcIp;
        PlcPort = config.PlcPort;
        IsScanEnabled = config.IsScanEnabled;
        SelectedScannerType = config.ScannerType;
        SerialPortName = config.SerialPortName;
        BaudRate = config.BaudRate;
        TcpScannerIp = config.TcpScannerIp;
        TcpScannerPort = config.TcpScannerPort;
        TriggerCommand = config.TriggerCommand;
        RetryCount = config.RetryCount;
       
        IsPrintEnabled =config.IsPrintEnabled;

    }


    /// <summary>
    /// 重置密码
    /// </summary>
    [RelayCommand]
    private async Task ResetPassword()
    {
        try
        {
            var success = await AdminPermissionExtensions.ShowChangePasswordDialogAsync();
            if (success)
            {
                await MessageDialogExtensions.ShowSuccessAsync("密码修改成功");
            }
        }
        catch (Exception e)
        {
            _logger.Error("修改密码异常");
            _logger.Error(e);
        }
    }

    [RelayCommand]
    private void SaveConfig()
    {
        var config = new SystemConfigModel
        {
            PlcIp = PlcIp,
            PlcPort = PlcPort,
            IsScanEnabled = IsScanEnabled,
            ScannerType = SelectedScannerType,
            SerialPortName = SerialPortName,
            BaudRate = BaudRate,
            TcpScannerIp = TcpScannerIp,
            TcpScannerPort = TcpScannerPort,
            TriggerCommand = TriggerCommand,
            RetryCount = RetryCount,
            IsPrintEnabled = IsPrintEnabled,
        };
        AppGlobal.CurSystemConfig = config;
        SystemConfigManager.Save(config);
       MainWindow.ShowToast("系统配置保存成功!!!");
    }
}
