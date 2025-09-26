using System.Drawing;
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
    private bool isError=true;
    
    public event Action<string> OnInputBarcodeFinish; 
    
    public Brush BarcodeColor => IsError ? Brushes.Red : Brushes.Green;
    
    [RelayCommand]
    private void ConfirmInput()
    {
        Console.WriteLine($"用户输入完成: {InputText}");
        Barcode = InputText;
        InputText = "";
        //扫码校验
        var barcode = Barcode;
        OnInputBarcodeFinish?.Invoke(barcode);
        
        //回写PLC结果
        // 可以触发事件、调用服务、更新状态等
    }

    public InputSelectorViewModel()
    {
      
    }
}
