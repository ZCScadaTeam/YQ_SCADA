using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;
using Avalonia.Controls;
using DiskSortMachine.APP.Extensions;
using DiskSortMachine.APP.Views.Dialogs;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 统一模式视图模型，管理手动模式和MES模式的切换
/// </summary>
public partial class UnifiedModeViewModel : ViewModelBase
{
    [ObservableProperty]
    private AutoTestViewModel _manualModeViewModel;
    
    [ObservableProperty]
    private MesModeViewModel _mesModeViewModel;
    
    private int _previousTabIndex = 0; // 保存之前的索引值，用于取消时恢复
    
    [ObservableProperty]
    private int _selectedTabIndex = 0; // 0 = MES模式, 1 = 手动模式
    
    /// <summary>
    /// 当前活动的 ViewModel（根据选中的 Tab 返回对应的 ViewModel）
    /// 索引0 = MES模式, 索引1 = 手动模式
    /// </summary>
    public ViewModelBase CurrentViewModel
    {
        get
        {
            // 确保索引在有效范围内（0 或 1）
            var index = SelectedTabIndex;
            if (index < 0)
            {
                index = 0;
            }
            else if (index > 1)
            {
                index = 1;
            }
            
            // 索引0 = MES模式, 索引1 = 手动模式
            if (index == 0)
            {
                return MesModeViewModel != null ? (ViewModelBase)MesModeViewModel : (ViewModelBase)ManualModeViewModel;
            }
            else
            {
                return ManualModeViewModel != null ? (ViewModelBase)ManualModeViewModel : (ViewModelBase)MesModeViewModel;
            }
        }
    }
    
    /// <summary>
    /// 是否为手动模式（索引1对应手动模式）
    /// </summary>
    public bool IsManualMode => SelectedTabIndex == 1;
    
    public UnifiedModeViewModel()
    {
    }
    
    public UnifiedModeViewModel(
        AutoTestViewModel manualModeViewModel,
        MesModeViewModel mesModeViewModel)
    {
        ManualModeViewModel = manualModeViewModel;
        MesModeViewModel = mesModeViewModel;
        _previousTabIndex = _selectedTabIndex;
        
        // 初始化时，只订阅当前模式的事件
        UpdateEventSubscriptions(-1, _selectedTabIndex);
    }
    
    /// <summary>
    /// 请求切换Tab（由View调用，显示确认对话框）
    /// </summary>
    public void RequestTabSwitch(int newIndex)
    {
        // 确保索引在有效范围内
        if (newIndex < 0 || newIndex > 1)
        {
            return;
        }
        
        // 如果索引没有变化，不需要处理
        if (newIndex == _previousTabIndex)
        {
            return;
        }
        
        // 异步显示确认对话框
        _ = ConfirmTabSwitchAsync(newIndex);
    }
    
    partial void OnSelectedTabIndexChanged(int value)
    {
        // 确保索引在有效范围内（0 或 1）
        // TabControl 只有2个TabItem，索引范围是 0-1
        if (value < 0 || value > 1)
        {
            // 使用 Dispatcher 延迟修正，避免在属性变更通知中直接修改属性
            Dispatcher.UIThread.Post(() =>
            {
                if (SelectedTabIndex < 0)
                {
                    SelectedTabIndex = 0;
                }
                else if (SelectedTabIndex > 1)
                {
                    SelectedTabIndex = 1;
                }
            }, DispatcherPriority.Background);
            return;
        }
        
        // 如果索引没有变化，不需要处理
        if (value == _previousTabIndex)
        {
            return;
        }
        
        // 管理事件订阅：取消旧模式的事件订阅，订阅新模式的事件
        UpdateEventSubscriptions(_previousTabIndex, value);
        
        // 更新之前的索引（用于确认后）
        _previousTabIndex = value;
        OnPropertyChanged(nameof(CurrentViewModel));
        OnPropertyChanged(nameof(IsManualMode));
    }
    
    /// <summary>
    /// 更新事件订阅：只让当前活动的 ViewModel 订阅事件
    /// </summary>
    private void UpdateEventSubscriptions(int oldIndex, int newIndex)
    {
        // 取消旧模式的事件订阅
        if (oldIndex == 0 && MesModeViewModel is BaseModeViewModel oldMesVm)
        {
            oldMesVm.UnsubscribeEvents();
        }
        else if (oldIndex == 1 && ManualModeViewModel is BaseModeViewModel oldManualVm)
        {
            oldManualVm.UnsubscribeEvents();
        }
        
        // 订阅新模式的事件
        if (newIndex == 0 && MesModeViewModel is BaseModeViewModel newMesVm)
        {
            newMesVm.IsMesMode = true;
            newMesVm.SubscribeEvents();
        }
        else if (newIndex == 1 && ManualModeViewModel is BaseModeViewModel newManualVm)
        {
            newManualVm.IsMesMode = false;
            newManualVm.SubscribeEvents();
        }
    }
    
    /// <summary>
    /// 确认Tab切换
    /// </summary>
    private async Task ConfirmTabSwitchAsync(int newIndex)
    {
        try
        {
            // 获取模式名称
            string currentMode = _previousTabIndex == 0 ? "MES模式" : "手动模式";
            string targetMode = newIndex == 0 ? "MES模式" : "手动模式";

            // 如果目标模式和当前模式相同，不需要切换
            if (currentMode == targetMode)
            {
                return;
            }

            // 获取主窗口
            var mainWindow = Avalonia.Application.Current?.ApplicationLifetime is
                Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null;

            if (mainWindow == null)
            {
                // 如果无法获取主窗口，直接切换
                _previousTabIndex = newIndex;
                OnPropertyChanged(nameof(CurrentViewModel));
                OnPropertyChanged(nameof(IsManualMode));
                return;
            }

            // 请求管理员权限（使用静态方法，可从ViewModel调用）
            var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("操作需要管理员权限");

            if (!hasPermission)
            {
                await MessageDialogExtensions.ShowWarningAsync("权限验证失败");
                return;
            }

            // 显示确认对话框
            bool confirmed = await mainWindow.ShowConfirmAsync(
                "切换模式确认",
                $"确定要切换到{targetMode}吗？"
            );

            if (confirmed)
            {
                //TODO 切换模式的日志
                // 用户确认，更新索引
                Dispatcher.UIThread.Post(() =>
                {
                    SelectedTabIndex = newIndex;
                    _previousTabIndex = newIndex;
                    OnPropertyChanged(nameof(SelectedTabIndex));
                    OnPropertyChanged(nameof(CurrentViewModel));
                    OnPropertyChanged(nameof(IsManualMode));
                }, DispatcherPriority.Normal);
            }
            else
            {
                // 用户取消，保持原索引不变（已经在View中恢复了）
                // 不需要额外操作
            }
        }
        catch (Exception ex)
        {
            // 如果出现异常，恢复原索引
            Dispatcher.UIThread.Post(() =>
            {
                SelectedTabIndex = _previousTabIndex;
                OnPropertyChanged(nameof(SelectedTabIndex));
            }, DispatcherPriority.Normal);

            // 记录错误（如果有日志服务）
            System.Diagnostics.Debug.WriteLine($"Tab切换确认失败: {ex.Message}");
        }
        finally
        {
           
        }
    }
}

