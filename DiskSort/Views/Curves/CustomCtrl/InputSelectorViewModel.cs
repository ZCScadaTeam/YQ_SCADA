using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class InputSelectorViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _inputText;
 
    [ObservableProperty]
    private bool _isChecked;

    [ObservableProperty]
    private string barcode;

    [ObservableProperty]
    private bool isError = true;
    
    [ObservableProperty]
    private string err;
    
    public event Action<string> OnInputBarcodeFinish; 
    
    [ObservableProperty]
    private IBrush barcodeColor = Brushes.Red;
    
    
    [RelayCommand]
    private void ConfirmInput()
    {
        Console.WriteLine($"用户输入完成: {InputText}");
        Barcode = InputText;
        InputText = "";
        //扫码校验
        var barcode = Barcode;
        Err = "NG";
        IsError = true;
     
        OnInputBarcodeFinish?.Invoke(barcode);
        
        //回写PLC结果
        // 可以触发事件、调用服务、更新状态等
    }

    public InputSelectorViewModel()
    {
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
