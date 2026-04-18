using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurveCollect.APP.Views.Printer;
using CurveCollect.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Services;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Localization;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.Localization;
using DiskSortMachine.APP.Services.MES;
using DiskSortMachine.APP.Serives.MES;
using DiskSortMachine.APP.ViewModels.Base;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.SystemConfig;
using INET.Tools;
using Scada.APP.DataCollection.Config;
using Ursa.Controls;
using ZC;
using ZC.IOC;
using AlarmRecordViewModel = DiskSortMachine.APP.Views.Query.AlarmRecordViewModel;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class SortMainViewModel : LocalizableViewModel
{
    private readonly AutoPlcService _autoPlcService;
    private readonly WePlcService _wePlcService;
    private readonly MesEnvironmentManager _mesEnvManager;
    private readonly MesInterceptionService _mesInterceptionService;
    private readonly AutoPlcMesPrintService _autoPlcMesPrintService;
    private readonly LanguageConfigManager _languageConfigManager;
    private readonly MesUploadService _mesUploadService;
    private readonly MesConfig _mesConfig;
    
    #region 多语言支持
    
    [ObservableProperty]
    private string _currentLanguageName = "中文";
    
    #endregion
    
    #region PLC连接状态
    
    [ObservableProperty]
    private string _autoPlcStatus = "";
    
    [ObservableProperty]
    private string _wePlcStatus = "";
    
    [ObservableProperty]
    private string _statusMessage = "";
    
    private System.Timers.Timer? _statusUpdateTimer;
    
    #endregion
    
    #region MES环境状态（数据采集平台）
    
    [ObservableProperty]
    private string _mesEnvironmentText = "";
    
    [ObservableProperty]
    private string _mesEnvironmentColor = "#4CAF50";
    
    [ObservableProperty]
    private string _mesAlarmUrl = "";
    
    [ObservableProperty]
    private string _mesStatusUrl = "";
    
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
    private AlarmRecordViewModel _curAlarmRecordViewModel;
    
    
    [ObservableProperty]
    private UnifiedModeViewModel _curUnifiedModeViewModel;
    
    [ObservableProperty]
    private PnViewModel _curPnViewModel;
    
    [ObservableProperty]
    private DiskWorkRecordQueryPage  _curDiskWorkRecordViewModel;
    
    [ObservableProperty]
    private ViewModels.GearMappingViewModel _curGearMappingViewModel;
    
    [ObservableProperty]
    private DataCollection.RealtimeAlarmViewModel _curRealtimeAlarmViewModel;

    [ObservableProperty]
    private ProductionMonitorViewModel _curProductionMonitorViewModel;

    [ObservableProperty]
    private PrintConfigViewModel _curPrintConfigViewModel;

    [ObservableProperty]
    private AssemblyTraceQueryViewModel _curAssemblyTraceQueryViewModel;
	
    public object CurMainContent
    {
        get
        {
            var vm = CurMainViewModel;
            return vm switch
            {
            
                UnifiedModeViewModel => CurUnifiedModeViewModel,
                LogViewModel =>CurLogViewModel,
                SystemConfigViewModel=>CurSystemConfigViewModel,
                DataRecordViewModel =>CurDataRecordViewModel,
                PLCIO.PlcSignalViewModel =>CurPlcSignalViewModel,
                AlarmRecordViewModel=>CurAlarmRecordViewModel,
                PnViewModel=>CurPnViewModel,
                DiskWorkRecordQueryPage =>CurDiskWorkRecordViewModel,
                ViewModels.GearMappingViewModel=>CurGearMappingViewModel,
                DataCollection.RealtimeAlarmViewModel=>CurRealtimeAlarmViewModel,
                ProductionMonitorViewModel => CurProductionMonitorViewModel,
                PrintConfigViewModel => CurPrintConfigViewModel,
                AssemblyTraceQueryViewModel => CurAssemblyTraceQueryViewModel,
            };
        }
    }
    
    private readonly AppLogger _logger;
    
    public SortMainViewModel() : base(null!)
    {
        // This constructor is for design-time support only
        // It should not be used at runtime
        throw new InvalidOperationException("This constructor is for design-time support only. Use the parameterized constructor instead.");
    }
    
    public SortMainViewModel(
        LogViewModel logViewModel,
        SystemConfigViewModel systemConfigViewModel,
        DataRecordViewModel  dataRecordViewModel,
        PLCIO.PlcSignalViewModel plcSignalViewModel,
        AlarmRecordViewModel alarmRecordViewModel,
        UnifiedModeViewModel unifiedModeViewModel,
        PnViewModel pnViewModel,
        DiskWorkRecordQueryPage diskworkRecordViewModel,
        ViewModels.GearMappingViewModel gearMappingViewModel,
        DataCollection.RealtimeAlarmViewModel realtimeAlarmViewModel,
        ProductionMonitorViewModel productionMonitorViewModel,
        PrintConfigViewModel printConfigViewModel,
        AssemblyTraceQueryViewModel assemblyTraceQueryViewModel,
        AutoPlcService autoPlcService,
        WePlcService wePlcService,
        MesEnvironmentManager mesEnvManager,
        MesInterceptionService mesInterceptionService,
        AutoPlcMesPrintService autoPlcMesPrintService,
        LocalizationService localizationService,
        LanguageConfigManager languageConfigManager,
        MesUploadService mesUploadService,
        MesConfig mesConfig,
        [Inject(Name = "主界面框架")]AppLogger logger
        ) : base(localizationService)
    {
        CurDiskWorkRecordViewModel = diskworkRecordViewModel;
        CurGearMappingViewModel = gearMappingViewModel;
        CurRealtimeAlarmViewModel = realtimeAlarmViewModel;
        CurProductionMonitorViewModel = productionMonitorViewModel;
        CurPrintConfigViewModel = printConfigViewModel;
        CurAssemblyTraceQueryViewModel = assemblyTraceQueryViewModel;
        _logger = logger;
        _autoPlcService = autoPlcService;
        _wePlcService = wePlcService;
        _mesEnvManager = mesEnvManager;
        _mesInterceptionService = mesInterceptionService;
        _autoPlcMesPrintService = autoPlcMesPrintService;
        _languageConfigManager = languageConfigManager;
        _mesUploadService = mesUploadService;
        _mesConfig = mesConfig;
        CurPnViewModel = pnViewModel;
        CurAlarmRecordViewModel = alarmRecordViewModel;
        CurDataRecordViewModel = dataRecordViewModel;
        CurLogViewModel = logViewModel;
      
        CurSystemConfigViewModel = systemConfigViewModel;
        CurPlcSignalViewModel = plcSignalViewModel;
        CurUnifiedModeViewModel = unifiedModeViewModel;
       
        // 初始化当前语言名称
        UpdateCurrentLanguageName();
        
        // 订阅PLC连接状态变化
        SubscribePlcStatus();
        
        // 初始化MES环境状态
        InitializeMesEnvironment();
        
        // 初始化数据采集平台MES环境状态
        InitializeDataCollectionMesEnvironment();
        
        ShowMainPage();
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
                
                AutoPlcStatus = autoConnected ? GetString(TranslationKeys.Status.Connected) : GetString(TranslationKeys.Status.Disconnected);
                WePlcStatus = weConnected ? GetString(TranslationKeys.Status.Connected) : GetString(TranslationKeys.Status.Disconnected);
                
                // 更新状态消息
                if (autoConnected && weConnected)
                {
                    StatusMessage = GetString(TranslationKeys.Status.AllDevicesConnected);
                }
                else if (!autoConnected && !weConnected)
                {
                    StatusMessage = GetString(TranslationKeys.Status.DevicesNotConnected);
                }
                else
                {
                    StatusMessage = GetString(TranslationKeys.Status.PartialDevicesConnected);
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
        CurMainViewModel = CurProductionMonitorViewModel;
    }

    [RelayCommand]
    public void ShowPrintRecipePage()
    {
        CurMainViewModel = CurPrintConfigViewModel;
    }

    [RelayCommand]
    public void ShowAssemblyTraceQueryPage()
    {
        CurMainViewModel = CurAssemblyTraceQueryViewModel;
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
    
    [RelayCommand]
    public void ShowRealtimeAlarmPage()
    {
        CurMainViewModel = CurRealtimeAlarmViewModel;
    }
    
    /// <summary>
    /// 初始化数据采集平台MES环境状态
    /// </summary>
    private void InitializeDataCollectionMesEnvironment()
    {
        UpdateDataCollectionMesEnvironmentDisplay();
    }
    
    /// <summary>
    /// 更新数据采集平台MES环境显示
    /// </summary>
    private void UpdateDataCollectionMesEnvironmentDisplay()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var currentEnv = _mesUploadService.GetCurrentEnvironment();
            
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
            
            MesAlarmUrl = _mesConfig.GetAlarmUploadUrl();
            MesStatusUrl = _mesConfig.GetStatusUploadUrl();
            
            _logger.Info($"数据采集MES环境显示已更新: {MesEnvironmentText}");
            _logger.Info($"报警URL: {MesAlarmUrl}");
            _logger.Info($"状态URL: {MesStatusUrl}");
        });
    }
    
    /// <summary>
    /// 切换数据采集平台MES环境
    /// </summary>
    [RelayCommand]
    private async Task SwitchDataCollectionMesEnvironment()
    {
        try
        {
            var currentEnv = _mesUploadService.GetCurrentEnvironment();
            var targetEnv = currentEnv == MesEnvironment.Production ? MesEnvironment.Test : MesEnvironment.Production;
            var targetEnvText = targetEnv == MesEnvironment.Production ? "正式环境" : "测试环境";
            
            // 确认对话框
            var result = await MessageBox.ShowAsync(
                $"确定要切换到【{targetEnvText}】吗？\n\n" +
                $"当前环境：{(currentEnv == MesEnvironment.Production ? "正式环境" : "测试环境")}\n\n" +
                $"切换后将立即生效并保存，无需重启程序。",
                "确认切换MES环境",
                button: MessageBoxButton.YesNo,
                icon: MessageBoxIcon.Question);
            
            if (result != MessageBoxResult.Yes)
            {
                return;
            }
            
            // 执行切换（异步保存到配置文件）
            await _mesUploadService.SwitchEnvironmentAsync(targetEnv);
            
            // 更新显示
            UpdateDataCollectionMesEnvironmentDisplay();
            
            await MessageBox.ShowAsync(
                $"MES环境已成功切换到【{targetEnvText}】并已保存\n\n" +
                $"报警URL：{_mesConfig.GetAlarmUploadUrl()}\n" +
                $"状态URL：{_mesConfig.GetStatusUploadUrl()}",
                "切换成功",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Success);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "切换数据采集MES环境异常");
            await MessageBox.ShowAsync(
                $"切换MES环境时发生异常：{ex.Message}",
                "错误",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Error);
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
                MesEnvironmentText = GetString(TranslationKeys.MesEnvironment.Production);
                MesEnvironmentColor = "#4CAF50"; // 绿色
            }
            else
            {
                MesEnvironmentText = GetString(TranslationKeys.MesEnvironment.Test);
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
    /// 直接调用AutoPlcMesPrintService的核心流程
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
            
            // 直接调用AutoPlcMesPrintService的核心打印流程
            // 传入isManualTrigger=true，跳过重复ID卡控
            await _autoPlcMesPrintService.ExecutePrintFlowAsync(plcDataString, CancellationToken.None, isManualTrigger: true);
            
            await MessageBox.ShowAsync(
                "手动打印流程已完成，请查看日志了解详情",
                "完成",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Information);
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
    
    #endregion
    
    #region 多语言切换功能
    
    /// <summary>
    /// 更新当前语言名称显示
    /// </summary>
    private void UpdateCurrentLanguageName()
    {
        CurrentLanguageName = _localization.CurrentLanguage switch
        {
            Models.Localization.Language.ChineseSimplified => "中文",
            Models.Localization.Language.English => "English",
            Models.Localization.Language.Thai => "ไทย",
            Models.Localization.Language.Malay => "Bahasa Melayu",
            _ => "中文"
        };
    }
    
    /// <summary>
    /// 语言切换命令
    /// </summary>
    [RelayCommand]
    private async Task SwitchLanguage()
    {
        try
        {
            _logger.Info("用户触发语言切换");
            
            // 创建并显示语言选择对话框
            var dialog = new LanguageSelectionDialog();
            var viewModel = new LanguageSelectionDialogViewModel();
            
            // 设置当前语言
            viewModel.SetCurrentLanguage(_localization.CurrentLanguage);
            
            dialog.DataContext = viewModel;
            
            // 设置关闭回调
            Language? selectedLanguage = null;
            viewModel.CloseAction = (result) =>
            {
                selectedLanguage = result;
                dialog.Close();
            };
            
            // 显示对话框
            await dialog.ShowDialog(Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null);
            
            // 如果用户取消或没有选择
            if (selectedLanguage == null)
            {
                _logger.Info("用户取消了语言切换");
                return;
            }
            
            // 如果选择的语言与当前语言相同，不需要切换
            if (selectedLanguage.Value == _localization.CurrentLanguage)
            {
                await MessageDialogExtensions.ShowInfoAsync(GetString(TranslationKeys.Language.Title), 
                    $"当前已经是 {GetLanguageDisplayName(selectedLanguage.Value)} 语言");
                return;
            }
            
            // 执行语言切换
            await _localization.SwitchLanguageAsync(selectedLanguage.Value);
            
            // 保存语言偏好
            await _languageConfigManager.SaveLanguagePreferenceAsync(selectedLanguage.Value);
            
            // 显示切换成功消息
            var successMessage = GetString(TranslationKeys.Language.SwitchSuccess, GetLanguageDisplayName(selectedLanguage.Value));
            await MessageDialogExtensions.ShowSuccessAsync(GetString(TranslationKeys.Language.Title), successMessage);
            
            _logger.Info($"语言已成功切换到: {GetLanguageDisplayName(selectedLanguage.Value)}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "语言切换失败");
            var errorMessage = GetString(TranslationKeys.Language.SwitchFailed);
            await MessageDialogExtensions.ShowErrorAsync(GetString(TranslationKeys.Common.Error), 
                $"{errorMessage}: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 获取语言显示名称
    /// </summary>
    private string GetLanguageDisplayName(Language language)
    {
        return language switch
        {
            Models.Localization.Language.ChineseSimplified => "中文",
            Models.Localization.Language.English => "English",
            Models.Localization.Language.Thai => "ไทย",
            Models.Localization.Language.Malay => "Bahasa Melayu",
            _ => "中文"
        };
    }
    
    /// <summary>
    /// 语言切换事件处理
    /// 重写基类方法以更新需要多语言的属性
    /// </summary>
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        
        _logger.Info($"SortMainViewModel响应语言切换: {e.OldLanguage} -> {e.NewLanguage}");
        
        // 更新当前语言名称
        UpdateCurrentLanguageName();
        
        // 更新PLC连接状态文本
        UpdatePlcStatus();
        
        // 更新MES环境显示文本
        UpdateMesEnvironmentDisplay();
        
        // 触发所有多语言相关属性的变更通知
        OnPropertyChanged(nameof(CurrentLanguageName));
        OnPropertyChanged(nameof(AutoPlcStatus));
        OnPropertyChanged(nameof(WePlcStatus));
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(MesEnvironmentText));
    }
    
    #endregion
}
