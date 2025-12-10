using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.MES;
using DiskSortMachine.APP.Serives.MES;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.SystemConfig;
using INET.Tools;
using Ursa.Controls;
using ZC;
using ZC.IOC;
using AlarmRecordViewModel = DiskSortMachine.APP.Views.Query.AlarmRecordViewModel;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class SortMainViewModel : ViewModelBase
{
    private readonly AutoPlcService _autoPlcService;
    private readonly WePlcService _wePlcService;
    private readonly MesEnvironmentManager _mesEnvManager;
    private readonly MesInterceptionService _mesInterceptionService;
    private readonly ScannerService _scannerService;
    private readonly MesPrintService _mesPrintService;
    
    #region PLC连接状态
    
    [ObservableProperty]
    private string _autoPlcStatus = "未连接";
    
    [ObservableProperty]
    private string _wePlcStatus = "未连接";
    
    [ObservableProperty]
    private string _statusMessage = "系统就绪";
    
    private System.Timers.Timer? _statusUpdateTimer;
    
    #endregion
    
    #region MES环境状态
    
    [ObservableProperty]
    private string _mesEnvironmentText = "正式环境";
    
    [ObservableProperty]
    private string _mesEnvironmentColor = "#4CAF50";
    
    #endregion
    [ObservableProperty]
    private LogViewModel _curLogViewModel;
    
    [ObservableProperty]
    private SystemConfigViewModel _curSystemConfigViewModel;
    
    [ObservableProperty]
    private DataRecordViewModel _curDataRecordViewModel;
    
    [ObservableProperty]
    private PLCIO.PlcSignalViewModel _curPlcSignalViewModel;
    
    [ObservableProperty]
    private ModelSelectorViewModel _curModelSelectorViewModel;
    
    
    [NotifyPropertyChangedFor(nameof(CurMainContent))]
    [ObservableProperty]
    private object curMainViewModel;
    
    [ObservableProperty]
    private Views.AA_Main.AutoTestViewModel _curAutoTestViewModel;
    
    [ObservableProperty]
    private AlarmRecordViewModel _curAlarmRecordViewModel;
    
    [ObservableProperty]
    private MesModeViewModel _curMesModeViewModel;
    
    [ObservableProperty]
    private UnifiedModeViewModel _curUnifiedModeViewModel;
    
    [ObservableProperty]
    private PnViewModel _curPnViewModel;
    
    [ObservableProperty]
    private DiskWorkRecordQueryPage  _curDiskWorkRecordViewModel;
    
    [ObservableProperty]
    private ViewModels.GearMappingViewModel _curGearMappingViewModel;
	
    public object CurMainContent
    {
        get
        {
            var vm = CurMainViewModel;
            return vm switch
            {
                Views.AA_Main.AutoTestViewModel => CurAutoTestViewModel,
                UnifiedModeViewModel => CurUnifiedModeViewModel,
                LogViewModel =>CurLogViewModel,
                SystemConfigViewModel=>CurSystemConfigViewModel,
                DataRecordViewModel =>CurDataRecordViewModel,
                PLCIO.PlcSignalViewModel =>CurPlcSignalViewModel,
                AlarmRecordViewModel=>CurAlarmRecordViewModel,
                MesModeViewModel=>CurMesModeViewModel,
                PnViewModel=>CurPnViewModel,
                DiskWorkRecordQueryPage =>CurDiskWorkRecordViewModel,
                ViewModels.GearMappingViewModel=>CurGearMappingViewModel,
                _ => CurUnifiedModeViewModel != null ? (object)CurUnifiedModeViewModel : CurAutoTestViewModel
            };
        }
    }
    
    private readonly AppLogger _logger;
    
    public SortMainViewModel()
    {
      
    }
    
    public SortMainViewModel(
        Views.AA_Main.AutoTestViewModel  autoTestViewModel,
        LogViewModel logViewModel,
        SystemConfigViewModel systemConfigViewModel,
        DataRecordViewModel  dataRecordViewModel,
        PLCIO.PlcSignalViewModel plcSignalViewModel,
        AlarmRecordViewModel alarmRecordViewModel,
        MesModeViewModel mesModeViewModel,
        UnifiedModeViewModel unifiedModeViewModel,
        PnViewModel pnViewModel,
        DiskWorkRecordQueryPage diskworkRecordViewModel,
        ViewModels.GearMappingViewModel gearMappingViewModel,
        AutoPlcService autoPlcService,
        WePlcService wePlcService,
        MesEnvironmentManager mesEnvManager,
        MesInterceptionService mesInterceptionService,
        ScannerService scannerService,
        MesPrintService mesPrintService,
        [Inject(Name = "主界面框架")]AppLogger logger
        )
    {
        CurDiskWorkRecordViewModel = diskworkRecordViewModel;
        CurGearMappingViewModel = gearMappingViewModel;
        _logger = logger;
        _autoPlcService = autoPlcService;
        _wePlcService = wePlcService;
        _mesEnvManager = mesEnvManager;
        _mesInterceptionService = mesInterceptionService;
        _scannerService = scannerService;
        _mesPrintService = mesPrintService;
        CurPnViewModel = pnViewModel;
        CurAlarmRecordViewModel = alarmRecordViewModel;
        CurDataRecordViewModel = dataRecordViewModel;
        CurLogViewModel = logViewModel;
        CurAutoTestViewModel = autoTestViewModel;
        CurSystemConfigViewModel = systemConfigViewModel;
        CurPlcSignalViewModel = plcSignalViewModel;
        CurMesModeViewModel = mesModeViewModel;
        CurUnifiedModeViewModel = unifiedModeViewModel;
       
        // 订阅PLC连接状态变化
        SubscribePlcStatus();
        
        // 初始化MES环境状态
        InitializeMesEnvironment();
        
        ShowUnifiedModePage();
    }
    
    /// <summary>
    /// 订阅PLC连接状态
    /// </summary>
    private void SubscribePlcStatus()
    {
        // AutoPLC状态变化事件
        _autoPlcService.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(_autoPlcService.IsConnected))
            {
                UpdatePlcStatus();
            }
        };
        
        // WePLC状态变化事件
        _wePlcService.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(_wePlcService.IsConnected))
            {
                UpdatePlcStatus();
            }
        };
        
        // 初始化状态
        UpdatePlcStatus();
        
        // 启动定时器，每秒轮询一次状态（确保状态同步）
        _statusUpdateTimer = new System.Timers.Timer(1000);
        _statusUpdateTimer.Elapsed += (s, e) => UpdatePlcStatus();
        _statusUpdateTimer.Start();
    }
    
    /// <summary>
    /// 更新PLC连接状态
    /// </summary>
    private void UpdatePlcStatus()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            try
            {
                // 直接读取PLC服务的IsConnected属性
                var autoConnected = _autoPlcService.IsConnected;
                var weConnected = _wePlcService.IsConnected;
                
                AutoPlcStatus = autoConnected ? "已连接" : "未连接";
                WePlcStatus = weConnected ? "已连接" : "未连接";
                
                // 更新状态消息
                if (autoConnected && weConnected)
                {
                    StatusMessage = "所有设备已连接";
                }
                else if (!autoConnected && !weConnected)
                {
                    StatusMessage = "设备未连接";
                }
                else
                {
                    StatusMessage = "部分设备未连接";
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "更新PLC状态失败");
            }
        });
    }

    [RelayCommand]
    public void ShowMainPage()
    {
        CurMainViewModel = CurUnifiedModeViewModel != null ? (object)CurUnifiedModeViewModel : CurAutoTestViewModel;
    }
    
    [RelayCommand]
    public void ShowUnifiedModePage()
    {
        CurMainViewModel = CurUnifiedModeViewModel != null ? (object)CurUnifiedModeViewModel : CurAutoTestViewModel;
    }
    
    
    [RelayCommand]
    public void ShowLogPage()
    {
        CurMainViewModel = CurLogViewModel;
    }
    
    [RelayCommand]
    public async Task ShowSystemConfigPage()
    {
        try
        {
            // 请求管理员权限（使用静态方法，可从ViewModel调用）
            var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("操作需要管理员权限");
        
            if (!hasPermission)
            {
                await MessageDialogExtensions.ShowWarningAsync("权限验证失败，操作已取消");
                return;
            }
            CurMainViewModel = CurSystemConfigViewModel;
        }
        catch (Exception e)
        {
            _logger.Error("切换系统配置界面错误");
            _logger.Error(e);
        }
    }
    
    [RelayCommand]
    public void ShowPlcIOPage()
    {
        CurMainViewModel = CurPlcSignalViewModel;
    }
    
    [RelayCommand]
    public void ShowDataRecordPage()
    {
        CurMainViewModel = CurDiskWorkRecordViewModel;
    }
    
    [RelayCommand]
    private async Task ShowProdConfigPage()
    {
        try
        {
            // 请求管理员权限（使用静态方法，可从ViewModel调用）
            var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("操作需要管理员权限");
            if (!hasPermission)
            {
                await MessageDialogExtensions.ShowWarningAsync("权限验证失败，操作已取消");
                return;
            }
        }
        catch (Exception e)
        {
            _logger.Error("切换产品配方界面错误");
            _logger.Error(e);
        }
    }
    
    [RelayCommand]
    public void ShowAlarmPage()
    {
        CurMainViewModel = CurAlarmRecordViewModel;
    }
    
    [RelayCommand]
    public void ShowMesPage()
    {
        // 使用统一模式视图，切换到MES模式Tab
        // 注意：索引0 = MES模式, 索引1 = 手动模式
        if (CurUnifiedModeViewModel != null)
        {
            CurMainViewModel = CurUnifiedModeViewModel;
            CurUnifiedModeViewModel.SelectedTabIndex = 0; // MES模式（索引0）
        }
        else
        {
            CurMainViewModel = CurMesModeViewModel;
        }
    }
    
    [RelayCommand]
    public void ShowPnQueryPage()
    {
        CurMainViewModel = CurPnViewModel;
    }
    
    [RelayCommand]
    public async Task ShowGearMappingPage()
    {
        try
        {
            // 请求管理员权限
            var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("档位配置需要管理员权限");
            
            if (!hasPermission)
            {
                await MessageDialogExtensions.ShowWarningAsync("权限验证失败，操作已取消");
                return;
            }
            
            CurMainViewModel = CurGearMappingViewModel;
        }
        catch (Exception e)
        {
            _logger.Error("切换档位配置界面错误");
            _logger.Error(e);
        }
    }
    
    #region MES环境切换
    
    /// <summary>
    /// 初始化MES环境状态
    /// </summary>
    private void InitializeMesEnvironment()
    {
        // 更新当前环境显示
        UpdateMesEnvironmentDisplay();
        
        // 订阅环境切换事件
        _mesEnvManager.EnvironmentChanged += OnMesEnvironmentChanged;
    }
    
    /// <summary>
    /// 更新MES环境显示
    /// </summary>
    private void UpdateMesEnvironmentDisplay()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var currentEnv = _mesEnvManager.CurrentEnvironment;
            
            if (currentEnv == MesEnvironment.Production)
            {
                MesEnvironmentText = "正式环境";
                MesEnvironmentColor = "#4CAF50"; // 绿色
            }
            else
            {
                MesEnvironmentText = "测试环境";
                MesEnvironmentColor = "#FF9800"; // 橙色
            }
            
            _logger.Info($"MES环境显示已更新: {MesEnvironmentText} ({_mesEnvManager.CurrentUrl})");
        });
    }
    
    /// <summary>
    /// MES环境切换事件处理
    /// </summary>
    private void OnMesEnvironmentChanged(object? sender, MesEnvironmentChangedEventArgs e)
    {
        _logger.Info($"MES环境已切换: {e.OldEnvironment} -> {e.NewEnvironment}");
        _logger.Info($"URL变更: {e.OldUrl} -> {e.NewUrl}");
        
        // 更新显示
        UpdateMesEnvironmentDisplay();
        
        // 更新MES服务的BaseUrl
        _mesInterceptionService.UpdateBaseUrl(e.NewUrl);
    }
    
    /// <summary>
    /// 切换MES环境命令
    /// </summary>
    [RelayCommand]
    private async Task SwitchMesEnvironment()
    {
        try
        {
            // 请求管理员权限
            var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("切换MES环境需要管理员权限");
            
            if (!hasPermission)
            {
                await MessageBox.ShowAsync(
                    "权限验证失败，操作已取消",
                    "提示",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Warning);
                return;
            }
            
            var currentEnv = _mesEnvManager.CurrentEnvironment;
            var targetEnv = currentEnv == MesEnvironment.Production ? MesEnvironment.Test : MesEnvironment.Production;
            var targetEnvText = targetEnv == MesEnvironment.Production ? "正式环境" : "测试环境";
            var targetUrl = targetEnv == MesEnvironment.Production ? _mesEnvManager.ProductionUrl : _mesEnvManager.TestUrl;
            
            // 确认对话框
            var result = await MessageBox.ShowAsync(
                $"确定要切换到【{targetEnvText}】吗？\n\n" +
                $"当前环境：{(currentEnv == MesEnvironment.Production ? "正式环境" : "测试环境")}\n" +
                $"当前URL：{_mesEnvManager.CurrentUrl}\n\n" +
                $"目标环境：{targetEnvText}\n" +
                $"目标URL：{targetUrl}\n\n" +
                $"切换后将立即生效，无需重启程序。",
                "确认切换MES环境",
                button: MessageBoxButton.YesNo,
                icon: MessageBoxIcon.Question);
            
            if (result != MessageBoxResult.Yes)
            {
                return;
            }
            
            // 执行切换
            var success = await _mesEnvManager.SwitchEnvironmentAsync(targetEnv);
            
            if (success)
            {
                await MessageBox.ShowAsync(
                    $"MES环境已成功切换到【{targetEnvText}】\n\n" +
                    $"新URL：{_mesEnvManager.CurrentUrl}\n\n" +
                    $"配置已保存，下次启动将自动使用此环境。",
                    "切换成功",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Success);
            }
            else
            {
                await MessageBox.ShowAsync(
                    $"切换MES环境失败，请查看日志了解详情。",
                    "切换失败",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "切换MES环境异常");
            await MessageBox.ShowAsync(
                $"切换MES环境时发生异常：{ex.Message}",
                "错误",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Error);
        }
    }
    
    #endregion
    
    #region 手动打印功能
    
    /// <summary>
    /// 手动触发MES打印
    /// 对应老程序的button1_Click_1方法
    /// </summary>
    [RelayCommand]
    private async Task ManualMesPrint()
    {
        try
        {
            _logger.Info("手动触发MES打印");
            
            // 检查PLC连接
            if (!_autoPlcService.IsConnected)
            {
                await MessageBox.ShowAsync(
                    "自动收包机PLC未连接，无法执行手动打印",
                    "错误",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Error);
                return;
            }
            
            // 读取PLC地址DB1001.536的数据
            var plcDataString = await _autoPlcService.ReadStringAsync("DB1001.536", 254);
            _logger.Info($"读取PLC地址:DB1001.536数据：{plcDataString}");
            
            if (string.IsNullOrWhiteSpace(plcDataString))
            {
                await MessageBox.ShowAsync(
                    "PLC数据为空，请确保PLC已写入数据",
                    "提示",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Warning);
                return;
            }
            
            // 解析并上传MES
            var packageInfo = await ProcessMesDataForManualPrint(plcDataString);
            if (packageInfo == null)
            {
                await MessageBox.ShowAsync(
                    "数据解析失败，请检查数据格式",
                    "错误",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Error);
                return;
            }
            
            // 等待2秒
            await Task.Delay(2000);
            
            // 执行德利捷拍照
            var scanResult = await _scannerService.TriggerScanAsync(CancellationToken.None);
            _logger.Info($"首次拍照结果：{scanResult}");
            
            // 检查拍照结果
            if (!scanResult.Contains("NG", StringComparison.OrdinalIgnoreCase))
            {
                // 拍照成功
                await HandleManualPrintSuccess(scanResult, packageInfo);
                
                await MessageBox.ShowAsync(
                    $"手动打印成功！\n\n条码：{scanResult}",
                    "成功",
                    button: MessageBoxButton.OK,
                    icon: MessageBoxIcon.Success);
            }
            else
            {
                // 拍照失败，启动重拍机制
                _logger.Info("首次结果为NG，启动重拍机制...");
                var retrySuccess = await RetryManualCapture(packageInfo);
                
                if (retrySuccess)
                {
                    await MessageBox.ShowAsync(
                        "重拍成功！",
                        "成功",
                        button: MessageBoxButton.OK,
                        icon: MessageBoxIcon.Success);
                }
                else
                {
                    // 重拍失败
                    await HandleManualPrintFailure(packageInfo);
                    
                    await MessageBox.ShowAsync(
                        "德利捷采集失败（三次重拍均失败）",
                        "失败",
                        button: MessageBoxButton.OK,
                        icon: MessageBoxIcon.Error);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "手动打印异常");
            await MessageBox.ShowAsync(
                $"手动打印异常：{ex.Message}",
                "错误",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Error);
        }
    }
    
    /// <summary>
    /// 处理MES数据（手动打印）
    /// </summary>
    private async Task<PackageInfo?> ProcessMesDataForManualPrint(string rawData)
    {
        try
        {
            // 解析数据：格式为 "挡位号,数量,设备ID,线别,侧边"
            var dataItems = rawData.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (dataItems.Length < 5)
            {
                _logger.Warn($"数据项不足（需5项，实际{dataItems.Length}项）：{string.Join(",", dataItems)}");
                return null;
            }
            
            var deviceId = dataItems[2].Trim();
            var line = dataItems[3].Trim();
            var side = dataItems[4].Trim();
            
            if (!byte.TryParse(dataItems[0].Trim(), out var gearNumber) ||
                !byte.TryParse(dataItems[1].Trim(), out var quantity))
            {
                _logger.Warn("第1/2项数据无法转换为byte类型");
                return null;
            }
            
            _logger.Info("开始上传MES数据！");
            
            // 调用MES打印接口
            var packageInfo = new PackageInfo
            {
                BinNumber = gearNumber,
                Barcode = deviceId,
                Quantity = quantity,
                PipelineName = line,
                SideCode = side,
                Timestamp = DateTime.Now
            };
            
            var result = await _mesPrintService.SendPrintRequestAsync(packageInfo, CancellationToken.None);
            
            if (result.IsOk())
            {
                _logger.Info("手动打印:MES上传流程完成");
            }
            else
            {
                _logger.Error($"MES打印请求失败: {result.Message}");
            }
            
            return packageInfo;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理MES数据异常");
            return null;
        }
    }
    
    /// <summary>
    /// 处理手动打印成功
    /// </summary>
    private async Task HandleManualPrintSuccess(string scanResult, PackageInfo packageInfo)
    {
        try
        {
            // 写入成功标志
            await _autoPlcService.WriteInt32Async("DB1001.1316", 1);
            _logger.Info("德利捷拍照成功");
            
            // 写入条码结果
            await _autoPlcService.WriteStringAsync("DB1001.1324", scanResult);
            _logger.Info($"拍照成功发送PLC条码ID: {scanResult}");
            
            // 上传MES打印成功结果
            await _mesPrintService.SendPrintSuccessAsync(packageInfo, CancellationToken.None);
            _logger.Info("打印成功接口MES上传成功");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理手动打印成功异常");
        }
    }
    
    /// <summary>
    /// 处理手动打印失败
    /// </summary>
    private async Task HandleManualPrintFailure(PackageInfo packageInfo)
    {
        try
        {
            // 写入失败标志
            await _autoPlcService.WriteInt32Async("DB1001.1316", 2);
            _logger.Warn("德利捷采集失败");
            
            // 上传MES打印失败结果
            await _mesPrintService.SendPrintFailureAsync(packageInfo, CancellationToken.None);
            _logger.Info("打印失败接口MES上传成功");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理手动打印失败异常");
        }
    }
    
    /// <summary>
    /// 重拍机制（手动打印，最多3次）
    /// </summary>
    private async Task<bool> RetryManualCapture(PackageInfo packageInfo)
    {
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                _logger.Info($"重拍准备：第{attempt}次，等待500ms...");
                await Task.Delay(500);
                
                var result = await _scannerService.TriggerScanAsync(CancellationToken.None);
                _logger.Info($"第{attempt}次重拍结果：{result}");
                
                if (!result.Contains("NG", StringComparison.OrdinalIgnoreCase))
                {
                    // 重拍成功
                    await HandleManualPrintSuccess(result, packageInfo);
                    _logger.Info($"第{attempt}次重拍成功！停止重拍");
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"重拍异常（第{attempt}次）");
            }
        }
        
        _logger.Warn("三次重拍均失败，结果仍为NG");
        return false;
    }
    
    #endregion
}
