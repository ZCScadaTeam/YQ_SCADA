using Avalonia.Controls;
using Avalonia.Threading;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class LogCtrl : UserControl
{
    private bool _isFirstLoad = true;
    
    public LogCtrl()
    {
        InitializeComponent();
        
        this.AttachedToVisualTree += async (_, _) =>
        {
            if (DataContext is LogViewModel vm)
            {
                // 首次加载时延迟初始化
                if (_isFirstLoad)
                {
                    _isFirstLoad = false;
                    
                    // 延迟100ms让界面先显示出来
                    await Task.Delay(100);
                    await vm.InitializeAsync();
                }
                
                // 自动滚动到底部
                vm.NewLogAdd += () =>
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        // 使用ListBox的滚动
                        if (LogListBox?.ItemCount > 0)
                        {
                            LogListBox.ScrollIntoView(LogListBox.ItemCount - 1);
                        }
                    });
                };
            }
        };
        
        // 从视觉树分离时重置状态
        this.DetachedFromVisualTree += (_, _) =>
        {
            if (DataContext is LogViewModel vm)
            {
                vm.ResetInitialization();
            }
        };
    }
}