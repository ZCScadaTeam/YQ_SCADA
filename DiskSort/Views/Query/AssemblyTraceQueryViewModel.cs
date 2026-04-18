using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Views.AA_Main;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Query;

public partial class AssemblyTraceQueryViewModel : ViewModelBase
{
    private readonly ProductAssemblyRecordService _db;
    private readonly AutoPackageAppConfig _appConfig;
    private readonly AppLogger _logger;

    public ObservableCollection<AssemblySummaryRowVm> Rows { get; } = new();

    [ObservableProperty] private DateTimeOffset? rangeStartDate;
    [ObservableProperty] private DateTimeOffset? rangeEndDate;
    [ObservableProperty] private bool useSingleDate;
    [ObservableProperty] private DateTimeOffset? singleDate;
    [ObservableProperty] private string keyword = "";
    [ObservableProperty] private string takeInput = "200";
    [ObservableProperty] private string resultTip = "";

    public AssemblyTraceQueryViewModel(
        ProductAssemblyRecordService db,
        AutoPackageAppConfig appConfig,
        [Inject(Name = nameof(AssemblyTraceQueryViewModel))] AppLogger logger)
    {
        _db = db;
        _appConfig = appConfig;
        _logger = logger;

        // 默认最近 1 天
        var today = DateTimeOffset.Now.Date;
        RangeStartDate = today.AddDays(-1);
        RangeEndDate = today.AddDays(1);
        SingleDate = today;
    }

    public ScrewDataConfig GetCurrentScrewDataConfig() => _appConfig.ScrewData;

    [RelayCommand]
    private async Task Query()
    {
        try
        {
            ResultTip = "查询中...";
            Rows.Clear();

            var take = 200;
            if (int.TryParse(TakeInput?.Trim(), out var v))
            {
                take = Math.Clamp(v, 1, 5000);
            }

            DateTime? fromUtc = null;
            DateTime? toUtcExclusive = null;

            if (UseSingleDate)
            {
                var d = (SingleDate ?? DateTimeOffset.Now.Date).Date;
                fromUtc = ToUtcLocalDayStart(d);
                toUtcExclusive = ToUtcLocalDayStart(d.AddDays(1));
            }
            else
            {
                if (RangeStartDate is not null)
                {
                    fromUtc = ToUtcLocalDayStart(RangeStartDate.Value.Date);
                }
                if (RangeEndDate is not null)
                {
                    // 结束日期按“包含当天”处理：+1 天作为上限
                    var end = RangeEndDate.Value.Date.AddDays(1);
                    toUtcExclusive = ToUtcLocalDayStart(end);
                }
            }

            var list = await _db.QueryCompletedAsync(fromUtc, toUtcExclusive, Keyword, take).ConfigureAwait(true);
            var sd = _appConfig.ScrewData;
            foreach (var r in list)
            {
                Rows.Add(AssemblySummaryRowVm.FromRecord(r, sd.Op10LeftScrewCount, sd.Op10RightScrewCount, sd.Op20ScrewCount));
            }

            ResultTip = $"共 {Rows.Count} 条";
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "[追溯查询] 查询失败");
            ResultTip = "查询失败，请查看日志";
        }
    }

    [RelayCommand]
    private void Clear()
    {
        Keyword = "";
        Rows.Clear();
        ResultTip = "";
    }

    private static DateTime ToUtcLocalDayStart(DateTime localDate)
    {
        var dt = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Local);
        return dt.ToUniversalTime();
    }
}

