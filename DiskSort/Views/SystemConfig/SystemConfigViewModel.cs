using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Config;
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

    [ObservableProperty] private bool screwGunTcpEnabled = true;
    [ObservableProperty] private bool op10LeftGunEnabled = true;
    [ObservableProperty] private bool op10RightGunEnabled = true;
    [ObservableProperty] private bool op20GunEnabled = true;
    [ObservableProperty] private int screwGunReconnectIntervalMs = 3000;
    [ObservableProperty] private string op10LeftGunIp = "127.0.0.1";
    [ObservableProperty] private int op10LeftGunPort = 9001;
    [ObservableProperty] private string op10RightGunIp = "127.0.0.1";
    [ObservableProperty] private int op10RightGunPort = 9002;
    [ObservableProperty] private string op20GunIp = "127.0.0.1";
    [ObservableProperty] private int op20GunPort = 9003;
    [ObservableProperty] private int gunTcpConnectTimeoutMs = 2000;
    [ObservableProperty] private int gunTcpSendTimeoutMs = 2000;

    // 螺丝颗数配置（输入框，保存应用后才生效）
    [ObservableProperty] private string op10LeftScrewCountInput = "2";
    [ObservableProperty] private string op10RightScrewCountInput = "2";
    [ObservableProperty] private string op20ScrewCountInput = "10";
    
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
    private readonly AutoPackageAppConfig? _appConfig;

    public SystemConfigViewModel()
    {
        LoadConfig(); // ✅ 加载配置文件
        deviceModes = Enum.GetValues(typeof(DeviceMode)).Cast<DeviceMode>().ToList();
    }
    
    public SystemConfigViewModel(
        AutoPackageAppConfig appConfig,
      [Inject(Name = "SystemConfigViewModel")]  AppLogger logger)
    {
        _appConfig = appConfig;
        _logger = logger;
        LoadConfig(); // ✅ 加载配置文件
        deviceModes = Enum.GetValues(typeof(DeviceMode)).Cast<DeviceMode>().ToList();
        LoadScrewCountsFromAppConfig();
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
        ScrewGunTcpEnabled = config.ScrewGunTcpEnabled;
        Op10LeftGunEnabled = config.Op10LeftGunEnabled;
        Op10RightGunEnabled = config.Op10RightGunEnabled;
        Op20GunEnabled = config.Op20GunEnabled;
        ScrewGunReconnectIntervalMs = config.ScrewGunReconnectIntervalMs;
        Op10LeftGunIp = config.Op10LeftGunIp;
        Op10LeftGunPort = config.Op10LeftGunPort;
        Op10RightGunIp = config.Op10RightGunIp;
        Op10RightGunPort = config.Op10RightGunPort;
        Op20GunIp = config.Op20GunIp;
        Op20GunPort = config.Op20GunPort;
        GunTcpConnectTimeoutMs = config.GunTcpConnectTimeoutMs;
        GunTcpSendTimeoutMs = config.GunTcpSendTimeoutMs;

    }

    private void LoadScrewCountsFromAppConfig()
    {
        if (_appConfig is null)
        {
            return;
        }

        Op10LeftScrewCountInput = _appConfig.ScrewData.Op10LeftScrewCount.ToString();
        Op10RightScrewCountInput = _appConfig.ScrewData.Op10RightScrewCount.ToString();
        Op20ScrewCountInput = _appConfig.ScrewData.Op20ScrewCount.ToString();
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
            ScrewGunTcpEnabled = ScrewGunTcpEnabled,
            Op10LeftGunEnabled = Op10LeftGunEnabled,
            Op10RightGunEnabled = Op10RightGunEnabled,
            Op20GunEnabled = Op20GunEnabled,
            ScrewGunReconnectIntervalMs = ScrewGunReconnectIntervalMs,
            Op10LeftGunIp = Op10LeftGunIp,
            Op10LeftGunPort = Op10LeftGunPort,
            Op10RightGunIp = Op10RightGunIp,
            Op10RightGunPort = Op10RightGunPort,
            Op20GunIp = Op20GunIp,
            Op20GunPort = Op20GunPort,
            GunTcpConnectTimeoutMs = GunTcpConnectTimeoutMs,
            GunTcpSendTimeoutMs = GunTcpSendTimeoutMs,
        };
        AppGlobal.CurSystemConfig = config;
        SystemConfigManager.Save(config);
       MainWindow.ShowToast("系统配置保存成功!!!");
    }

    [RelayCommand]
    private void SaveAndApplyScrewCounts()
    {
        if (_appConfig is null)
        {
            MainWindow.ShowToast("未加载主配置，无法应用螺丝颗数");
            return;
        }

        static int ParseClamp(string s, int def)
        {
            if (!int.TryParse(s?.Trim(), out var v))
            {
                v = def;
            }
            return Math.Clamp(v, 1, 50);
        }

        var newLeft = ParseClamp(Op10LeftScrewCountInput, _appConfig.ScrewData.Op10LeftScrewCount);
        var newRight = ParseClamp(Op10RightScrewCountInput, _appConfig.ScrewData.Op10RightScrewCount);
        var newOp2 = ParseClamp(Op20ScrewCountInput, _appConfig.ScrewData.Op20ScrewCount);

        _appConfig.ScrewData.Op10LeftScrewCount = newLeft;
        _appConfig.ScrewData.Op10RightScrewCount = newRight;
        _appConfig.ScrewData.Op20ScrewCount = newOp2;

        // 回写输入框为规范值
        Op10LeftScrewCountInput = newLeft.ToString();
        Op10RightScrewCountInput = newRight.ToString();
        Op20ScrewCountInput = newOp2.ToString();

        var path = AppGlobal.AutoPackageConfigJsonPath;
        if (string.IsNullOrWhiteSpace(path))
        {
            _logger?.Warn("[螺丝颗数] 未设置 AutoPackageConfigJsonPath，无法写入配置文件");
            MainWindow.ShowToast("未设置配置文件路径，无法保存");
            return;
        }

        try
        {
            ConfigLoader.SaveToFile(_appConfig, path);
            _logger?.Info($"[螺丝颗数] 已保存并应用：工位1左={newLeft}, 右={newRight}, 工位2={newOp2} → {path}");
            AppGlobal.RaiseScrewCountConfigApplied();
            MainWindow.ShowToast("螺丝颗数已保存并应用");
        }
        catch (Exception ex)
        {
            _logger?.Error(ex, "[螺丝颗数] 保存配置文件失败");
            MainWindow.ShowToast("螺丝颗数保存失败，请看日志");
        }
    }
}
