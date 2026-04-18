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
    
    /// <summary>
    /// 字符输入的最大时间间隔（毫秒），超过此值认为是键盘输入
    /// 扫码输入时，字符间隔通常很短（<50ms），键盘输入间隔较长（>200ms）
    /// </summary>
    private const int MaxInputIntervalMs = 200;
    
    /// <summary>
    /// 扫码输入的最小时间间隔（毫秒），用于判断是否为连续扫码输入
    /// </summary>
    private const int MinScanIntervalMs = 50;
    
    private DispatcherTimer? _inputTimer;
    
    /// <summary>
    /// 用于记录字符输入的时间间隔
    /// </summary>
    private Stopwatch _inputIntervalStopwatch = new Stopwatch();
    
    /// <summary>
    /// 记录上一次字符输入的时间
    /// </summary>
    private DateTime _lastCharInputTime = DateTime.MinValue;
    
    /// <summary>
    /// 是否已经开始记录输入
    /// </summary>
    private bool _isInputStarted = false;
    
    /// <summary>
    /// 记录输入开始的时间
    /// </summary>
    private DateTime _inputStartTime = DateTime.MinValue;
    
    /// <summary>
    /// 记录上一次输入的文本长度，用于检测文本变化
    /// </summary>
    private int _lastTextLength = 0;
    
    private Key lastKey = Key.Back;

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

        if (AppGlobal.PCName != AppGlobal.MyPCName)
        {
            //切换为英文输入法
            ScanInputBox.GotFocus += (_, __) => InputLanguageHelper.SwitchToEnglish();
        }
        
        ScanInputBox.TextChanged += ScanInputBoxOnTextChanged;
        
        // 监听 ViewModel 的 AllowKeyboardInput 属性变化
        this.DataContextChanged += (_, _) =>
        {
            if (DataContext is ScanInputViewModel vm)
            {
                vm.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(vm.AllowKeyboardInput))
                    {
                        // 如果允许键盘输入，重置检测状态
                        if (vm.AllowKeyboardInput)
                        {
                            ResetInputDetection();
                        }
                    }
                    
                    if (args.PropertyName == nameof(vm.IsFocused))
                    {
                        // 如果允许键盘输入，重置检测状态
                        if (vm.IsFocused)
                        {
                            FocusOn();
                        }
                    }
                };
            }
        };
    }

    /// <summary>
    /// 重置输入检测状态
    /// </summary>
    private void ResetInputDetection()
    {
        _isInputStarted = false;
        _lastCharInputTime = DateTime.MinValue;
        _inputStartTime = DateTime.MinValue;
        _lastTextLength = 0;
        _inputIntervalStopwatch.Reset();
    }

    /// <summary>
    /// 文本变化事件处理
    /// </summary>
    private void ScanInputBoxOnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (DataContext is not ScanInputViewModel vm)
            return;
        
        // 如果允许键盘输入，不进行检测
        if (vm.AllowKeyboardInput)
        {
            _lastTextLength = ScanInputBox.Text?.Length ?? 0;
            return;
        }
        
        var currentText = ScanInputBox.Text ?? string.Empty;
        var currentLength = currentText.Length;
        
        // 如果文本被清空，重置检测状态
        if (string.IsNullOrEmpty(currentText))
        {
            ResetInputDetection();
            return;
        }
        
        // 如果文本长度减少，可能是删除操作，重置检测
        if (currentLength < _lastTextLength)
        {
            ResetInputDetection();
            _lastTextLength = currentLength;
            return;
        }
        
        // 如果文本长度增加
        if (currentLength > _lastTextLength)
        {
            var currentTime = DateTime.Now;
            
            // 如果还没有开始检测，初始化检测状态
            if (!_isInputStarted)
            {
                _isInputStarted = true;
                _inputStartTime = currentTime;
                _lastCharInputTime = currentTime;
                _inputIntervalStopwatch.Restart();
                _lastTextLength = currentLength;
                return; // 第一个字符，不检测时间间隔
            }
            
            // 如果已经开始检测，检查时间间隔
            // 计算从上次输入到这次输入的时间间隔
            var interval = (currentTime - _lastCharInputTime).TotalMilliseconds;
            
            // 如果时间间隔超过阈值，认为是键盘输入，清空文本
            if (interval > MaxInputIntervalMs)
            {
                ClearInput($"检测到键盘输入（间隔{interval:F0}ms），已清空");
                return;
            }
            
            // 更新时间戳和计时器
            _lastCharInputTime = currentTime;
            _inputIntervalStopwatch.Restart();
        }
        
        _lastTextLength = currentLength;
    }
    
    /// <summary>
    /// 清空输入并重置检测状态
    /// </summary>
    private void ClearInput(string reason = "")
    {
        if (!string.IsNullOrEmpty(reason))
        {
            Console.WriteLine($"ScanInputCtrl: {reason}");
        }
        
        ScanInputBox.Text = "";
        ResetInputDetection();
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

    public void FocusOn()
    {
        ScanInputBox.Focus();
    }

    /// <summary>
    /// 键盘按键事件处理
    /// </summary>
    private void TextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not ScanInputViewModel vm)
            return;
        
        lastKey = e.Key;
        
        // 处理 Enter 键（扫码输入完成标志）
        if (e.Key == Key.Enter)
        {
            // 如果允许键盘输入，直接确认
            if (vm.AllowKeyboardInput)
            {
                if (vm.ConfirmInputCommand.CanExecute(null))
                {
                    vm.ConfirmInputCommand.Execute(null);
                }
                return;
            }
            
            // 如果不允许键盘输入，需要验证是否为扫码输入
            if (_isInputStarted)
            {
                var totalTime = (DateTime.Now - _inputStartTime).TotalMilliseconds;
                var currentText = ScanInputBox.Text ?? string.Empty;
                
                // 判断是否为扫码输入：
                // 1. 有文本内容
                // 2. 总输入时间合理（扫码通常很快，比如1秒内完成）
                // 3. 最后输入到Enter的时间间隔合理
                var lastInterval = _inputIntervalStopwatch.Elapsed.TotalMilliseconds;
                
                if (!string.IsNullOrEmpty(currentText) && 
                    totalTime < 5000 && // 总时间不超过5秒
                    lastInterval < MaxInputIntervalMs * 2) // 最后间隔不超过阈值2倍
                {
                    // 认为是扫码输入，确认输入
                    if (vm.ConfirmInputCommand.CanExecute(null))
                    {
                        vm.ConfirmInputCommand.Execute(null);
                    }
                }
                else
                {
                    // 不符合扫码输入特征，清空
                    ClearInput("Enter键输入不符合扫码特征，已清空");
                }
            }
            else
            {
                // 没有输入内容，直接确认（可能是空输入）
                if (vm.ConfirmInputCommand.CanExecute(null))
                {
                    vm.ConfirmInputCommand.Execute(null);
                }
            }
            
            // 重置检测状态
            ResetInputDetection();
        }
        else if (e.Key == Key.Back || e.Key == Key.Delete)
        {
            // 删除键，重置检测状态
            ResetInputDetection();
        }
    }
}