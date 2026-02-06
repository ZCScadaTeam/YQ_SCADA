using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;
using Avalonia.Controls;
using DiskSortMachine.APP.Extensions;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Services.Localization;
using DiskSortMachine.APP.ViewModels.Base;
using DiskSortMachine.APP.Models.Localization;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 统一模式视图模型，管理三个Tab页面的切换
/// </summary>
public partial class UnifiedModeViewModel : LocalizableViewModel
{
    [ObservableProperty]
    private FlowLineViewModel _flowLineViewModel;
    
    [ObservableProperty]
    private PackageMachineViewModel _packageMachineViewModel;
    
    [ObservableProperty]
    private ScannerViewModel _scannerViewModel;
    
    [ObservableProperty]
    private RfidTestViewModel _rfidTestViewModel;
    
    [ObservableProperty]
    private NgRfidViewModel _ngRfidViewModel;
    
    private int _previousTabIndex = 0; // 保存之前的索引值，用于取消时恢复
    
    [ObservableProperty]
    private int _selectedTabIndex = 0; // 0 = 分流线数据, 1 = 收包机, 2 = 扫码枪, 3 = RFID测试, 4 = NG RFID
    
    /// <summary>
    /// 当前活动的 ViewModel（根据选中的 Tab 返回对应的 ViewModel）
    /// 索引0 = 分流线数据, 索引1 = 收包机, 索引2 = 扫码枪, 索引3 = RFID测试, 索引4 = NG RFID
    /// </summary>
    public ViewModelBase CurrentViewModel
    {
        get
        {
            // 确保索引在有效范围内（0, 1, 2, 3, 4）
            var index = SelectedTabIndex;
            if (index < 0)
            {
                index = 0;
            }
            else if (index > 4)
            {
                index = 4;
            }
            
            // 索引0 = 分流线数据, 索引1 = 收包机, 索引2 = 扫码枪, 索引3 = RFID测试, 索引4 = NG RFID
            return index switch
            {
                0 => FlowLineViewModel ?? (ViewModelBase)PackageMachineViewModel,
                1 => PackageMachineViewModel ?? (ViewModelBase)FlowLineViewModel,
                2 => ScannerViewModel ?? (ViewModelBase)FlowLineViewModel,
                3 => NgRfidViewModel ?? (ViewModelBase)FlowLineViewModel,
                4 => RfidTestViewModel ?? (ViewModelBase)FlowLineViewModel,
                _ => FlowLineViewModel ?? (ViewModelBase)PackageMachineViewModel
            };
        }
    }
    
    public UnifiedModeViewModel():base(null)
    {
        throw new InvalidOperationException("This constructor is for design-time support only. Use the parameterized constructor instead.");
    }
    
    public UnifiedModeViewModel(
        LocalizationService localizationService,
        FlowLineViewModel flowLineViewModel,
        PackageMachineViewModel packageMachineViewModel,
        ScannerViewModel scannerViewModel,
        RfidTestViewModel rfidTestViewModel,
        NgRfidViewModel ngRfidViewModel)
        : base(localizationService)
    {
        FlowLineViewModel = flowLineViewModel;
        PackageMachineViewModel = packageMachineViewModel;
        ScannerViewModel = scannerViewModel;
        RfidTestViewModel = rfidTestViewModel;
        NgRfidViewModel = ngRfidViewModel;
        _previousTabIndex = _selectedTabIndex;
        
        // 初始化时，所有ViewModel已经在各自的构造函数中订阅了事件
        // 不需要额外的订阅管理，保持所有事件订阅活跃
    }
    
    /// <summary>
    /// 请求切换Tab（由View调用，显示确认对话框）
    /// </summary>
    public void RequestTabSwitch(int newIndex)
    {
        return;
    }
    
    partial void OnSelectedTabIndexChanged(int value)
    {
        // 确保索引在有效范围内（0, 1, 2, 3, 4）
        // TabControl 有5个TabItem，索引范围是 0-4
        if (value < 0 || value > 4)
        {
            // 使用 Dispatcher 延迟修正，避免在属性变更通知中直接修改属性
            Dispatcher.UIThread.Post(() =>
            {
                if (SelectedTabIndex < 0)
                {
                    SelectedTabIndex = 0;
                }
                else if (SelectedTabIndex > 4)
                {
                    SelectedTabIndex = 4;
                }
            }, DispatcherPriority.Background);
            return;
        }
        
        // 如果索引没有变化，不需要处理
        if (value == _previousTabIndex)
        {
            return;
        }
        
        // ✅ 不管理事件订阅，保持所有ViewModel的事件订阅活跃
        // 这样可以确保即使Tab未激活，数据也能正常记录
        
        // 更新之前的索引
        _previousTabIndex = value;
        OnPropertyChanged(nameof(CurrentViewModel));
    }
    
    /// <summary>
    /// 更新事件订阅：保持所有ViewModel的事件订阅，确保数据持续记录
    /// </summary>
    private void UpdateEventSubscriptions(int oldIndex, int newIndex)
    {
        // ✅ 不取消事件订阅！
        // 即使Tab未激活，也需要确保数据正常记录
        // 所有ViewModel在构造函数中订阅事件后，应该保持订阅状态
        // 这样可以确保：
        // 1. 分流线数据持续记录（即使用户在查看收包机Tab）
        // 2. 收包机数据持续记录（即使用户在查看扫码枪Tab）
        // 3. 扫码数据持续记录（即使用户在查看分流线Tab）
        
        // 注意：UI更新已经通过Dispatcher.UIThread.Post()确保线程安全
        // ObservableCollection的更新会自动通知UI，无论Tab是否激活
    }
    
    /// <summary>
    /// 确认Tab切换（如果需要的话）
    /// </summary>
    private async Task ConfirmTabSwitchAsync(int newIndex)
    {
        try
        {
            // 获取Tab名称
            string GetTabName(int index) => index switch
            {
                0 => GetString(TranslationKeys.UnifiedMode.FlowLineData),
                1 => GetString(TranslationKeys.UnifiedMode.PackageMachineData),
                2 => GetString(TranslationKeys.UnifiedMode.ScannerData),
                3 => GetString(TranslationKeys.UnifiedMode.NgRfidRecord),
                4 => GetString(TranslationKeys.UnifiedMode.RfidTest),
                _ => "Unknown"
            };

            string currentTab = GetTabName(_previousTabIndex);
            string targetTab = GetTabName(newIndex);

            // 如果目标Tab和当前Tab相同，不需要切换
            if (currentTab == targetTab)
            {
                return;
            }

            // 直接切换，不需要确认对话框
            _previousTabIndex = newIndex;
            OnPropertyChanged(nameof(CurrentViewModel));
        }
        catch (Exception ex)
        {
            // 如果出现异常，恢复原索引
            Dispatcher.UIThread.Post(() =>
            {
                SelectedTabIndex = _previousTabIndex;
                OnPropertyChanged(nameof(SelectedTabIndex));
            }, DispatcherPriority.Normal);

            // 记录错误
            System.Diagnostics.Debug.WriteLine($"Tab切换失败: {ex.Message}");
        }
    }
}

