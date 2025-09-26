using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSortMachine.APP.Models;

public partial class ReportDataItem : ObservableObject
{
    [ObservableProperty]
    private string index = string.Empty;

    [ObservableProperty]
    private string dateTime = string.Empty;

    [ObservableProperty]
    private string materialNo = string.Empty;

    [ObservableProperty]
    private string mpn = string.Empty;

    [ObservableProperty]
    private string workType = string.Empty;

    [ObservableProperty]
    private string motherTrayQuantity = string.Empty;

    [ObservableProperty]
    private string diskSortQuantity = string.Empty;

    [ObservableProperty]
    private string afterDiskSortQuantity = string.Empty;

    [ObservableProperty]
    private string status = string.Empty;

    [ObservableProperty]
    private string operatorName = string.Empty;

    [ObservableProperty]
    private string remarks = string.Empty;
} 