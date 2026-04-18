using System.Collections.ObjectModel;
using System.Runtime.Serialization;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurveCollect.APP.Serives;
using CurveCollect.APP.Views;
using DiskSortMachine.APP;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Views;
using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;
using ZC.IOC;

namespace CurveCollect.APP.Models;

public partial class PrintRecipe:ObservableObject
{
    /// <summary>
    /// 产品配方名称
    /// </summary>
    [ObservableProperty]
    private string name;
    
    /// <summary>
    /// 打印模版文件路径
    /// </summary>
    [ObservableProperty] private string btwPath;

    [ObservableProperty] private string printerName;
    
    /// <summary>
    /// 零件号
    /// </summary>
    [ObservableProperty] private string partNumber;
    
    /// <summary>
    /// 供应商代码
    /// </summary>
    [ObservableProperty]private string supplierCode;

    [ObservableProperty] private string printSNTemplate;
 
    [ObservableProperty] private string _序列号绑定变量名 = null!;
    
    [ObservableProperty] private string _序列号重置变量 = null!;
    
    [ObservableProperty] private int _序列号长度;
    [ObservableProperty] private string _序列号重置模式 = null!;
    [ObservableProperty] private int _序列号重置初始值;
    [ObservableProperty] private string? _分割符号;
    [ObservableProperty] private bool _启用参数设置;
    public ObservableCollection<PrintParameter> Parameters { get; set; } = new();


    [ObservableProperty] 
    private ObservableCollection<string> dateKeys = ["班次","长期","每日","每月","每年"];
    
    // 在反序列化后调用此方法重置为初始值
    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        InitializeDateKeys();
    }

    private void InitializeDateKeys()
    {
        DateKeys = new ObservableCollection<string>
        {
            "班次", "长期", "每日", "每月", "每年"
        };
    }
    
    public PrintRecipe()
    {
        //_printService = printService;
        _序列号重置模式 = DateKeys[0];
        _序列号绑定变量名 = Name;
    }

    [RelayCommand]
    public void AddParameter()
    {
        Parameters.Add(new PrintParameter());
    }

    [RelayCommand]
    public void RemoveParameter(PrintParameter parameter)
    {
        Parameters.Remove(parameter);
    }
    
    
    //导入打印模版
    [RelayCommand]
    private async Task OpenFileDialogAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择打印模版 btw 文件",
            AllowMultiple = false,
            Filters = { new FileDialogFilter { Name = "CSV 文件", Extensions = { "btw" } } }
        };

        var result = await dialog.ShowAsync(App.MainWindow);
        if (result == null || result.Length == 0)
            return;

        string filePath = result[0];
        string fileName = Path.GetFileNameWithoutExtension(filePath);
        BtwPath = filePath;
		
    }
    
    [RelayCommand]
    public void ReflashBtw()
    {
        var printService = App.Core.IOC.Get<PrintService>();
       bool flag = printService.ReflashTemplate(BtwPath);
       if (flag == true)
       {
           MainWindow.ShowToast("刷新模版成功...");
       }
    }
}