using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurveCollect.APP.Serives;
using DiskSortMachine.APP.Views;
using INET.Tools;
using Irihi.Avalonia.Shared.Contracts;
using ZC;
using ZC.IOC;

namespace CurveCollect.APP.Views.Config;

public partial class SerialNumberEditDialogViewModel : ViewModelBase, IDialogContext
{
    [ObservableProperty] private int _serialNumber = -1;
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private bool _hasError = false;
    
    public bool IsOK { get; set; }


    private readonly AppLogger _logger;
    private readonly MarkPrintCodeGenerator _markPrintCodeGenerator;
    public SerialNumberEditDialogViewModel(
        [Inject(Name = "SerialNumberEditDialogViewModel")]AppLogger logger,
        MarkPrintCodeGenerator printCodeGenerator)
    {
        _logger = logger;
        _markPrintCodeGenerator = printCodeGenerator;
    }
    
    // 配置属性
    public int MaxLength { get; set; } = 10;
    public long MaxValue { get; set; } = 999999999;
    public string Title { get; set; } = "修改流水号";
    
    partial void OnSerialNumberChanged(int value)
    {
        ValidateSerialNumber(value);
    }
    
    private void ValidateSerialNumber(int value)
    {
        HasError = false;
        ErrorMessage = "";
        
        // 验证长度
        if (value.ToString().Length > MaxLength)
        {
            HasError = true;
            ErrorMessage = $"流水号长度不能超过{MaxLength}位";
            return;
        }
        
        if (value > MaxValue)
        {
            HasError = true;
            ErrorMessage = $"流水号不能大于{MaxValue}";
            return;
        }
            
        if (value < 0)
        {
            HasError = true;
            ErrorMessage = "流水号必须大于0";
            return;
        }
    }

    public void Close()
    {
        RequestClose?.Invoke(this, null);
    }

    public event EventHandler<object?>? RequestClose;

    [RelayCommand]
    public void Ok()
    {
        ValidateSerialNumber(SerialNumber);
        if (!HasError)
        {
            int input =SerialNumber;
            if (input>=0)
            {
                Result<int> result = _markPrintCodeGenerator.ChangeSerial(SerialNumber);
                if (result.IsError())
                {
                    MainWindow.ShowNotification(result.Message,NotificationType.Error);
                    _logger.Error($"流水号更新失败: {result.Message}");
                }
                else
                {
                    MainWindow.ShowNotification("修改成功");
                    IsOK = true;
                    Close();
                }
            }
          
        }
    }

    [RelayCommand]
    public void Cancel()
    {
        SerialNumber = -1;
        HasError = false;
        ErrorMessage = "";
        Close();
    }
    
    /// <summary>
    /// 设置初始流水号值
    /// </summary>
    /// <param name="initialValue">初始值</param>
    public void SetInitialValue(int  initialValue)
    {
        SerialNumber = initialValue;
    }
    
    /// <summary>
    /// 配置验证规则
    /// </summary>
    /// <param name="maxLength">最大长度</param>
    /// <param name="maxValue">最大值</param>
    /// <param name="title">对话框标题</param>
    public void ConfigureValidation(int maxLength = 10, long maxValue = 999999999, string title = "修改流水号")
    {
        MaxLength = maxLength;
        MaxValue = maxValue;
        Title = title;
    }
}
