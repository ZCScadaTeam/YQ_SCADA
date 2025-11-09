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
    private string err;
    
    public event Action<string> OnInputBarcodeFinish; 
    
    [ObservableProperty]
    private IBrush barcodeColor = Brushes.Red;
    
    
    [RelayCommand]
    private void ConfirmInput()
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

            OnInputBarcodeFinish?.Invoke(barcode);
        }
        catch (Exception e)
        {
            logger.Error("扫码输入处理异常");
            logger.Error(e);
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
