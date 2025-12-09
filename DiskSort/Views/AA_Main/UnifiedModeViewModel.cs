using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;
using Avalonia.Controls;
using DiskSortMachine.APP.Extensions;
using DiskSortMachine.APP.Views.Dialogs;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 统一模式视图模型，管理三个Tab页面的切换
/// </summary>
public partial class UnifiedModeViewModel : ViewModelBase
{
    [ObservableProperty]
    private FlowLineViewModel _flowLineViewModel;
    
    [ObservableProperty]
    private PackageMachineViewModel _packageMachineViewModel;
    
    [ObservableProperty]
    private ScannerViewModel _scannerViewModel;
    
    private int _previousTabIndex = 0; // 保存之前的索引值，用于取消时恢复
    
    [ObservableProperty]
    private int _selectedTabIndex = 0; // 0 = 分流线数据, 1 = 收包机, 2 = 扫码枪
    
    /// <summary>
    /// 当前活动的 ViewModel（根据选中的 Tab 返回对应的 ViewModel）
    /// 索引0 = 分流线数据, 索引1 = 收包机, 索引2 = 扫码枪
    /// </summary>
    public ViewModelBase CurrentViewModel
    {
        get
        {
            // 确保索引在有效范围内（0, 1, 2）
            var index = SelectedTabIndex;
            if (index < 0)
            {
                index = 0;
            }
            else if (index > 2)
            {
                index = 2;
            }
            
            // 索引0 = 分流线数据, 索引1 = 收包机, 索引2 = 扫码枪
            return index switch
            {
                0 => FlowLineViewModel ?? (ViewModelBase)PackageMachineViewModel,
                1 => PackageMachineViewModel ?? (ViewModelBase)FlowLineViewModel,
                2 => ScannerViewModel ?? (ViewModelBase)FlowLineViewModel,
                _ => FlowLineViewModel ?? (ViewModelBase)PackageMachineViewModel
            };
        }
    }
    
    public UnifiedModeViewModel()
    {
    }
    
    public UnifiedModeViewModel(
        FlowLineViewModel flowLineViewModel,
        PackageMachineViewModel packageMachineViewModel,
        ScannerViewModel scannerViewModel)
    {
        FlowLineViewModel = flowLineViewModel;
        PackageMachineViewModel = packageMachineViewModel;
        ScannerViewModel = scannerViewModel;
        _previousTabIndex = _selectedTabIndex;
        
        // 初始化时，只订阅当前Tab的事件
        UpdateEventSubscriptions(-1, _selectedTabIndex);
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
        // 确保索引在有效范围内（0, 1, 2）
        // TabControl 有3个TabItem，索引范围是 0-2
        if (value < 0 || value > 2)
        {
            // 使用 Dispatcher 延迟修正，避免在属性变更通知中直接修改属性
            Dispatcher.UIThread.Post(() =>
            {
                if (SelectedTabIndex < 0)
                {
                    SelectedTabIndex = 0;
                }
                else if (SelectedTabIndex > 2)
                {
                    SelectedTabIndex = 2;
                }
            }, DispatcherPriority.Background);
            return;
        }
        
        // 如果索引没有变化，不需要处理
        if (value == _previousTabIndex)
        {
            return;
        }
        
        // 管理事件订阅：取消旧Tab的事件订阅，订阅新Tab的事件
        UpdateEventSubscriptions(_previousTabIndex, value);
        
        // 更新之前的索引
        _previousTabIndex = value;
        OnPropertyChanged(nameof(CurrentViewModel));
    }
    
    /// <summary>
    /// 更新事件订阅：只让当前活动的 ViewModel 订阅事件
    /// </summary>
    private void UpdateEventSubscriptions(int oldIndex, int newIndex)
    {
        // 取消旧Tab的事件订阅
        switch (oldIndex)
        {
            case 0:
                FlowLineViewModel?.UnsubscribeEvents();
                break;
            case 1:
                PackageMachineViewModel?.UnsubscribeEvents();
                break;
            case 2:
                ScannerViewModel?.UnsubscribeEvents();
                break;
        }
        
        // 订阅新Tab的事件（如果需要的话，ViewModels已经在构造函数中订阅了）
        // 这里不需要重新订阅，因为ViewModels在创建时已经订阅了所有必要的事件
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
                0 => "分流线数据",
                1 => "收包机",
                2 => "扫码枪",
                _ => "未知"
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

