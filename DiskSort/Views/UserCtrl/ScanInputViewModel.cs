using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.UserCtrl;

public partial class ScanInputViewModel : ViewModelBase
{

    [ObservableProperty]
    private string _waterMark="二维码内容";
    
    [ObservableProperty]
    private string _inputText;
 
    [ObservableProperty]
    private bool _isChecked;

    [ObservableProperty]
    private string barcode;

    [ObservableProperty]
    private bool isError = true;
    
    [ObservableProperty]
    private bool isEnabled = true;

    [ObservableProperty]
    private bool isFocused = false;



    public void SetFocus()
    {
        IsFocused = false;
        IsFocused = true;
    }


    [ObservableProperty]
    private string err;
    
    /// <summary>
    /// 扫码输入完成事件（同步版本，已废弃，建议使用 OnInputBarcodeFinishAsync）
    /// </summary>
    [Obsolete("建议使用 OnInputBarcodeFinishAsync 异步事件")]
    public event Action<string>? OnInputBarcodeFinish;
    
    /// <summary>
    /// 扫码输入完成异步事件（推荐使用）
    /// </summary>
    public event Func<string, Task>? OnInputBarcodeFinishAsync;
    
    /// <summary>
    /// 异步事件完成信号源，用于等待同步事件处理完成
    /// </summary>
    private TaskCompletionSource<bool>? _eventCompletionSource;
    
    [ObservableProperty]
    private IBrush barcodeColor = Brushes.Red;
    
    /// <summary>
    /// 是否允许键盘输入，默认值为false（只允许扫码输入）
    /// </summary>
    [ObservableProperty]
    private bool allowKeyboardInput = false;
    
    /// <summary>
    /// 通知事件处理完成（由外部事件订阅者调用）
    /// </summary>
    public void NotifyEventCompleted()
    {
        _eventCompletionSource?.TrySetResult(true);
    }
    
    /// <summary>
    /// 通知事件处理失败（由外部事件订阅者调用）
    /// </summary>
    public void NotifyEventFailed(Exception? exception = null)
    {
        if (exception != null)
            _eventCompletionSource?.TrySetException(exception);
        else
            _eventCompletionSource?.TrySetResult(false);
    }
    
    [RelayCommand]
    private async Task ConfirmInput()
    {
        try
        {
            IsEnabled = false;
            Console.WriteLine($"用户输入完成: {InputText}");
            Barcode = InputText;
            //扫码校验
            var barcode = Barcode;
            Err = "NG";
            IsError = true;

            // 优先使用异步事件
            if (OnInputBarcodeFinishAsync != null && OnInputBarcodeFinishAsync.GetInvocationList().Length > 0)
            {
                // 使用异步事件，直接等待所有订阅者完成
                try
                {
                    var tasks = OnInputBarcodeFinishAsync.GetInvocationList()
                        .Cast<Func<string, Task>>()
                        .Select(handler => handler(barcode));
                    
                    // 等待所有异步事件处理完成，设置超时
                    var timeoutTask = Task.Delay(TimeSpan.FromSeconds(30));
                    var allTasks = tasks.ToList();
                    allTasks.Add(timeoutTask);
                    
                    var completedTask = await Task.WhenAny(allTasks);
                    
                    if (completedTask == timeoutTask)
                    {
                        logger?.Warn("等待异步事件处理完成超时（30秒）");
                    }
                    else
                    {
                        // 等待所有任务完成（除了超时任务）
                        await Task.WhenAll(tasks);
                    }
                }
                catch (Exception ex)
                {
                    logger?.Error($"异步事件处理异常: {ex.Message}");
                }
            }
            // 兼容旧的同步事件
            else if (OnInputBarcodeFinish != null && OnInputBarcodeFinish.GetInvocationList().Length > 0)
            {
                // 创建任务完成源，用于等待事件处理完成
                _eventCompletionSource = new TaskCompletionSource<bool>();
                
                // 触发同步事件
                OnInputBarcodeFinish?.Invoke(barcode);
                
                // 等待事件处理完成（最多等待30秒）
                try
                {
                    var timeoutTask = Task.Delay(TimeSpan.FromSeconds(30));
                    var completedTask = await Task.WhenAny(_eventCompletionSource.Task, timeoutTask);
                    
                    if (completedTask == timeoutTask)
                    {
                        logger?.Warn("等待同步事件处理完成超时（30秒），事件订阅者需要调用 NotifyEventCompleted()");
                        _eventCompletionSource?.TrySetCanceled();
                    }
                    else
                    {
                        var result = await _eventCompletionSource.Task;
                        if (!result)
                        {
                            logger?.Warn("事件处理返回失败");
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger?.Error($"等待同步事件处理完成时发生异常: {ex.Message}");
                }
                finally
                {
                    _eventCompletionSource = null;
                }
            }
            else
            {
                // 没有事件订阅者，直接完成
                logger?.Debug("没有事件订阅者，直接完成");
            }
        }
        catch (Exception e)
        {
            logger?.Error("扫码输入处理异常");
            logger?.Error(e);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    public ScanInputViewModel()
    {
        // 初始化颜色
        UpdateBarcodeColor();
    }
    
    
    private readonly AppLogger logger;
    public ScanInputViewModel(
        [Inject(Name = "ScanInputViewModel")]AppLogger logger)
    {
        this.logger = logger;
        // 初始化颜色
        UpdateBarcodeColor();
    }

    
    /// <summary>
    /// 当 IsError 属性改变后调用
    /// </summary>
    partial void OnIsErrorChanged(bool value)
    {
        UpdateBarcodeColor();
    }
    
    /// <summary>
    /// 更新条码颜色
    /// </summary>
    private void UpdateBarcodeColor()
    {
        BarcodeColor = IsError ? Brushes.Red : Brushes.Green;
    }
}
