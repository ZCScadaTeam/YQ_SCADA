using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Views;

namespace DiskSortMachine.APP.ViewModels;

public partial class DiskSortConfigViewModel : ViewModelBase
{
    [ObservableProperty]
    private string diskSortMachineIP = "192.168.1.100";

    [ObservableProperty]
    private string diskSortMachinePort = "8080";

    [ObservableProperty]
    private string connectionTimeout = "30";

    [ObservableProperty]
    private string retryCount = "3";

    [ObservableProperty]
    private string workMode = "自动模式";

    [ObservableProperty]
    private bool autoMode = true;

    [ObservableProperty]
    private string printerType = "网络打印机";

    [ObservableProperty]
    private string printerIP = "192.168.1.101";

    [ObservableProperty]
    private string printerPort = "9100";

    [ObservableProperty]
    private string labelSize = "100x50mm";

    [ObservableProperty]
    private string printOrientation = "横向";

    [ObservableProperty]
    private string motherTrayTemplate = "母盘标签模板1";

    [ObservableProperty]
    private string childTrayTemplate = "子盘标签模板1";

    [ObservableProperty]
    private string minDiskSortQuantity = "10";

    [ObservableProperty]
    private string maxDiskSortQuantity = "1000";

    [ObservableProperty]
    private string defaultDiskSortQuantity = "100";

    [ObservableProperty]
    private string diskSortPrecision = "±0.1mm";

    [ObservableProperty]
    private bool qualityCheck = true;

    [ObservableProperty]
    private bool autoCalibration = true;

    public ObservableCollection<string> WorkModeOptions { get; } = new()
    {
        "自动模式", "手动模式", "测试模式", "维护模式"
    };

    public ObservableCollection<string> PrinterTypeOptions { get; } = new()
    {
        "网络打印机", "USB打印机", "串口打印机", "蓝牙打印机"
    };

    public ObservableCollection<string> LabelSizeOptions { get; } = new()
    {
        "50x30mm", "100x50mm", "100x70mm", "150x100mm", "自定义"
    };

    public ObservableCollection<string> PrintOrientationOptions { get; } = new()
    {
        "横向", "纵向", "自动"
    };

    public ObservableCollection<string> LabelTemplateOptions { get; } = new()
    {
        "母盘标签模板1", "母盘标签模板2", "子盘标签模板1", "子盘标签模板2", "自定义模板"
    };

    public ObservableCollection<string> PrecisionOptions { get; } = new()
    {
        "±0.05mm", "±0.1mm", "±0.2mm", "±0.5mm", "±1.0mm"
    };

    public DiskSortConfigViewModel()
    {
        LoadDefaultConfig();
    }

    private void LoadDefaultConfig()
    {
        // 加载默认配置
    }

    [RelayCommand]
    private void SaveConfig()
    {
        // 保存配置到文件或数据库
    }

    [RelayCommand]
    private void LoadConfig()
    {
        // 从文件或数据库加载配置
    }

    [RelayCommand]
    private void ResetConfig()
    {
        LoadDefaultConfig();
    }

    [RelayCommand]
    private void ExportConfig()
    {
        // 导出配置到文件
    }

    [RelayCommand]
    private void ImportConfig()
    {
        // 从文件导入配置
    }

    [RelayCommand]
    private void TestPrint()
    {
        // 测试打印功能
    }

    [RelayCommand]
    private void PreviewMotherLabel()
    {
        // 预览母盘标签
    }

    [RelayCommand]
    private void PreviewChildLabel()
    {
        // 预览子盘标签
    }
} 