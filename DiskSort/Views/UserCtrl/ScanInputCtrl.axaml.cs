using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using DiskSortMachine.APP.Helper;

namespace DiskSortMachine.APP.Views.UserCtrl;

public partial class ScanInputCtrl : UserControl
{
    private DispatcherTimer? _focusTimer;
    
    private const int MaxMilliseconds = 200;
    
    private DispatcherTimer? _inputTimer;
    
    private Stopwatch  sw= new Stopwatch();
    
    private string lastInput =string.Empty;

    private bool isStartSw=false;
    
    private Key lastKey =Key.Back;
    private int lastInputLength = 0;

    public ScanInputCtrl()
    {
        InitializeComponent();
        //InitInputTimer();
        /*this.DataContextChanged += (_, _) =>
        {
            if (DataContext is UserCtrl.ScanInputViewModel vm)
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
                    if (DataContext is UserCtrl.ScanInputViewModel vm)
                    {
                        HandleFocus(vm.IsChecked);
                    }
                }
            });

        // 当控件从视觉树中移除时（比如切换界面）
        DetachedFromVisualTree += (_, _) => StopFocusTimer();*/

        if (Global.PCName!=Global.MyPCName)
        {
            //切换为英文输入法
            ScanInputBox.GotFocus += (_, __) => InputLanguageHelper.SwitchToEnglish();
        }
        ScanInputBox.TextChanged += ScanInputBoxOnTextChanged;
        ScanInputBox.TextInput += ScanInputBoxOnTextInput;
    }

    private void ScanInputBoxOnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!string.IsNullOrEmpty(ScanInputBox.Text))
        {
            lastInput = ScanInputBox.Text;
            if (isStartSw == false)
            {
                sw.Restart();
                isStartSw = true;
            }
            var milliseconds = sw.Elapsed.TotalMilliseconds;
            if (milliseconds > MaxMilliseconds)
            {
                sw.Stop();
                ScanInputBox.Text = "";
                lastInput = "";
                isStartSw = false;
            }
            else
            {
                sw.Restart();
            }
        }
        else
        {
            isStartSw = false;
        }
    }

    private void ScanInputBoxOnTextInput(object? sender, TextInputEventArgs e)
    {
        if (e.Text != null) lastInput = e.Text;
       

        /*var milliseconds = sw.ElapsedMilliseconds;
        if (milliseconds > MaxMilliseconds)
        {
            sw.Stop();
            ScanInputBox.Text = "";
            lastInput = "";
            isStartSw = false;
            e.Handled = true;
        }
        else
        {
            sw.Restart();
        }*/
    }

    private void InitInputTimer()
    {
        if (_inputTimer == null)
        {
            _inputTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _inputTimer.Tick += (_, _) =>
            {
                if (lastKey!=Key.Enter)
                {
                    
                }
                if (!ScanInputBox.IsFocused)
                    ScanInputBox.Focus();
                    
            };
            _inputTimer.Start();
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
        if (ScanInputBox.Text != null) 
            lastInputLength = ScanInputBox.Text.Length;
        else
        {
            lastInputLength = 0;
        }
        if (isStartSw==false)
        {
            sw.Restart();
        }
     
        
        lastKey = e.Key;
        if (e.Key == Key.Enter)
        {
            if (DataContext is UserCtrl.ScanInputViewModel vm && vm.ConfirmInputCommand.CanExecute(null))
            {
                vm.ConfirmInputCommand.Execute(null);
            }
        }
        else
        {
            var milliseconds = sw.Elapsed.TotalMilliseconds;
            if (milliseconds > MaxMilliseconds)
            {
                sw.Stop();
                ScanInputBox.Text = "";
                lastInput = "";
                isStartSw = false;
            }
            else
            {
                sw.Restart();
            }
        }
    }
}