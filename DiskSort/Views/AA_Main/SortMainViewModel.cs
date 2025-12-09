using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.SystemConfig;
using INET.Tools;
using ZC.IOC;
using AlarmRecordViewModel = DiskSortMachine.APP.Views.Query.AlarmRecordViewModel;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class SortMainViewModel : ViewModelBase
{
    private readonly AutoPlcService _autoPlcService;
    private readonly WePlcService _wePlcService;
    
    #region PLC连接状态
    
    [ObservableProperty]
    private string _autoPlcStatus = "未连接";
    
    [ObservableProperty]
    private string _wePlcStatus = "未连接";
    
    [ObservableProperty]
    private string _statusMessage = "系统就绪";
    
    private System.Timers.Timer? _statusUpdateTimer;
    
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
        [Inject(Name = "主界面框架")]AppLogger logger
        )
    {
        CurDiskWorkRecordViewModel = diskworkRecordViewModel;
        CurGearMappingViewModel = gearMappingViewModel;
        _logger = logger;
        _autoPlcService = autoPlcService;
        _wePlcService = wePlcService;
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
}
