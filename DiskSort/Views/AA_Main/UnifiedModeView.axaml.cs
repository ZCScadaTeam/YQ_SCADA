using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class UnifiedModeView : UserControl
{
    private TabControl? _tabControl;
    private bool _isInternalChange = false; // 标记是否为内部更新，避免触发确认对话框
    private int _lastKnownTabIndex = 0; // 保存最后已知的Tab索引
    
    public UnifiedModeView()
    {
        InitializeComponent();
        this.DataContextChanged += UnifiedModeView_DataContextChanged;
    }
    
    private void UnifiedModeView_DataContextChanged(object? sender, System.EventArgs e)
    {
        if (DataContext is UnifiedModeViewModel vm)
        {
            UpdateSharedPanel(vm);
            
            // 查找 TabControl 并订阅事件（只执行一次）
            if (_tabControl == null)
            {
                _tabControl = this.FindControl<TabControl>("ModeTabControl");
                if (_tabControl != null)
                {
                    _tabControl.SelectionChanged += TabControl_SelectionChanged;
                }
            }
            
            // 初始化时同步索引
            if (_tabControl != null && vm != null)
            {
                _isInternalChange = true;
                _lastKnownTabIndex = vm.SelectedTabIndex;
                _tabControl.SelectedIndex = vm.SelectedTabIndex;
                _isInternalChange = false;
            }
            
            vm.PropertyChanged += (s, args) =>
            {
                if (args.PropertyName == nameof(UnifiedModeViewModel.CurrentViewModel))
                {
                    UpdateSharedPanel(vm);
                }
                else if (args.PropertyName == nameof(UnifiedModeViewModel.SelectedTabIndex))
                {
                    UpdateSharedPanel(vm);
                    
                    // 同步 TabControl 的选中状态（如果是内部更新）
                    if (_tabControl != null && !_isInternalChange)
                    {
                        _isInternalChange = true;
                        _lastKnownTabIndex = vm.SelectedTabIndex;
                        _tabControl.SelectedIndex = vm.SelectedTabIndex;
                        _isInternalChange = false;
                    }
                }
            };
        }
    }
    
    private void TabControl_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        return;
        // 如果是内部更新，只更新最后已知的索引，不处理确认逻辑
        if (_isInternalChange)
        {
            if (_tabControl != null)
            {
                _lastKnownTabIndex = _tabControl.SelectedIndex;
            }
            return;
        }
        
        // 用户点击 Tab 时的处理
        if (_tabControl == null || DataContext is not UnifiedModeViewModel vm)
        {
            return;
        }
        
        int newIndex = _tabControl.SelectedIndex;
        int oldIndex = _lastKnownTabIndex;
        
        // 如果索引相同，不需要处理
        if (newIndex == oldIndex)
        {
            return;
        }
        
        // 立即恢复原索引，阻止切换
        _isInternalChange = true;
        _tabControl.SelectedIndex = oldIndex;
        _isInternalChange = false;
        
        // 触发 ViewModel 的确认逻辑（异步执行，不阻塞UI）
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                vm.RequestTabSwitch(newIndex);
            });
        });
    }
    
    private void UpdateSharedPanel(UnifiedModeViewModel vm)
    {
        if (this.FindControl<SharedControlPanel>("SharedPanel") is { } panel && vm != null)
        {
            var currentVm = vm.CurrentViewModel;
            if (currentVm != null)
            {
                panel.DataContext = currentVm;
            }
        }
    }
}

