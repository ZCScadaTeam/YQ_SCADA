using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DiskSortMachine.APP.Views.Query;

public partial class DiskSortReportViewModel : ViewModelBase
{
    [ObservableProperty]
    private DateTime? startDate = DateTime.Today.AddDays(-7);

    [ObservableProperty]
    private DateTime? endDate = DateTime.Today;

    [ObservableProperty]
    private string materialNo = string.Empty;

    [ObservableProperty]
    private string mpn = string.Empty;

    [ObservableProperty]
    private string workType = "全部";

    [ObservableProperty]
    private string status = "全部";

    [ObservableProperty]
    private string totalDiskSortCount = "0";

    [ObservableProperty]
    private string successDiskSortCount = "0";

    [ObservableProperty]
    private string failedDiskSortCount = "0";

    [ObservableProperty]
    private string successRate = "0%";

    [ObservableProperty]
    private string totalQuantity = "0";

    [ObservableProperty]
    private string averageDiskSortTime = "0分钟";

    [ObservableProperty]
    private string todayDiskSortCount = "0";

    [ObservableProperty]
    private string monthDiskSortCount = "0";

    [ObservableProperty]
    private int pageSize = 20;

    [ObservableProperty]
    private int currentPage = 1;

    [ObservableProperty]
    private int totalCount = 0;

    [ObservableProperty]
    private int totalPages = 0;

    [ObservableProperty]
    private ObservableCollection<ReportDataItem> reportDataItems = new();

    public ObservableCollection<string> WorkTypeOptions { get; } = new()
    {
        "全部", "需求截料(WH)", "WH截料(手动)", "Kit截料(手动)"
    };

    public ObservableCollection<string> StatusOptions { get; } = new()
    {
        "全部", "成功", "失败", "进行中", "已取消"
    };

    public ObservableCollection<int> PageSizeOptions { get; } = new()
    {
        10, 20, 50, 100
    };

    public string PageInfo => $"第 {CurrentPage} 页，共 {TotalPages} 页，总计 {TotalCount} 条记录";

    public DiskSortReportViewModel()
    {
        LoadSampleData();
        CalculateStatistics();
    }

    private void LoadSampleData()
    {
        ReportDataItems.Clear();
        for (int i = 1; i <= 50; i++)
        {
            ReportDataItems.Add(new ReportDataItem
            {
                Index = i.ToString("D3"),
                DateTime = DateTime.Now.AddDays(-i).ToString("yyyy-MM-dd HH:mm:ss"),
                MaterialNo = $"MAT{i:D4}",
                Mpn = $"MPN{i:D4}",
                WorkType = i % 3 == 0 ? "需求截料(WH)" : i % 3 == 1 ? "WH截料(手动)" : "Kit截料(手动)",
                MotherTrayQuantity = (100 + i * 10).ToString(),
                DiskSortQuantity = (50 + i * 5).ToString(),
                AfterDiskSortQuantity = (50 + i * 5).ToString(),
                Status = i % 4 == 0 ? "成功" : i % 4 == 1 ? "失败" : i % 4 == 2 ? "进行中" : "已取消",
                OperatorName = $"操作员{i % 5 + 1}",
                Remarks = i % 3 == 0 ? "正常分盘" : i % 3 == 1 ? "需要校准" : "质量检查通过"
            });
        }
        TotalCount = ReportDataItems.Count;
        TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    private void CalculateStatistics()
    {
        TotalDiskSortCount = ReportDataItems.Count.ToString();
        SuccessDiskSortCount = Enumerable.Count<ReportDataItem>(ReportDataItems, x => x.Status == "成功").ToString();
        FailedDiskSortCount = Enumerable.Count<ReportDataItem>(ReportDataItems, x => x.Status == "失败").ToString();
        
        if (int.TryParse((string?)TotalDiskSortCount, out int total) && total > 0)
        {
            double successRateValue = (double)int.Parse((string)SuccessDiskSortCount) / total * 100;
            SuccessRate = $"{successRateValue:F1}%";
        }

        TotalQuantity = Enumerable.Sum<ReportDataItem>(ReportDataItems, x => int.TryParse((string?)x.DiskSortQuantity, out int qty) ? qty : 0).ToString();
        TodayDiskSortCount = Enumerable.Count<ReportDataItem>(ReportDataItems, x => x.DateTime.StartsWith(DateTime.Today.ToString("yyyy-MM-dd"))).ToString();
        MonthDiskSortCount = Enumerable.Count<ReportDataItem>(ReportDataItems, x => x.DateTime.StartsWith(DateTime.Today.ToString("yyyy-MM"))).ToString();
    }

    [RelayCommand]
    private void Query()
    {
        // 实现查询逻辑
        LoadSampleData();
        CalculateStatistics();
    }

    [RelayCommand]
    private void ExportExcel()
    {
        // 实现导出Excel逻辑
    }

    [RelayCommand]
    private void PreviousPage()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            // 重新加载数据
        }
    }

    [RelayCommand]
    private void NextPage()
    {
        if (CurrentPage < TotalPages)
        {
            CurrentPage++;
            // 重新加载数据
        }
    }
} 