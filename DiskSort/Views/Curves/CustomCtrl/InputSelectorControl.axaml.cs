using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using DiskSortMachine.APP.Helper;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class InputSelectorControl : UserControl
{
    private DispatcherTimer? _focusTimer;

    public InputSelectorControl()
    {
        InitializeComponent();

        this.DataContextChanged += (_, _) =>
        {
            if (DataContext is InputSelectorViewModel vm)
            {
                vm.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(vm.IsChecked))
                        HandleFocus(vm.IsChecked);
                };
            }
        };
        // 监听可见性变化
        this.GetPropertyChangedObservable(IsVisibleProperty)
            .Subscribe(e =>
            {
                if (e.NewValue is bool isVisible && !isVisible)
                    StopFocusTimer();
                else
                {
                    if (DataContext is InputSelectorViewModel vm)
                    {
                        HandleFocus(vm.IsChecked);
                    }
                }
            });

        // 当控件从视觉树中移除时（比如切换界面）
        DetachedFromVisualTree += (_, _) => StopFocusTimer();

        if (AppGlobal.PCName!=AppGlobal.MyPCName)
        {
            //切换为英文输入法
            ScanInputBox.GotFocus += (_, __) => InputLanguageHelper.SwitchToEnglish();
        }
      

    }

    private void StopFocusTimer()
    {
        _focusTimer?.Stop();
        _focusTimer = null;
    }

    private void HandleFocus(bool enableFocus)
    {
        if (enableFocus)
        {
            if (IsVisible == false)
            {
                _focusTimer?.Stop();
                _focusTimer = null;
            }

            if (_focusTimer == null)
            {
                _focusTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(500)
                };
                _focusTimer.Tick += (_, _) =>
                {
                    if (!ScanInputBox.IsFocused)
                        ScanInputBox.Focus();
                    
                };
                _focusTimer.Start();
            }
        }
        else
        {
            _focusTimer?.Stop();
            _focusTimer = null;
        }
    }

    private void TextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (DataContext is InputSelectorViewModel vm && vm.ConfirmInputCommand.CanExecute(null))
            {
                vm.ConfirmInputCommand.Execute(null);
            }
        }
    }
}