using System.Collections.ObjectModel;
using System.Linq.Expressions;
using AppZC.MgnDu.Core.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Curves;

namespace DiskSortMachine.APP.Views.Query
{
    /// <summary>
    /// 报警记录查询ViewModel
    /// </summary>
    public partial class DiskWorkRecordViewModel : ViewModelBase
    {
        private DiskWorkRecordQueryPage? _view;
        public void AttachView(DiskWorkRecordQueryPage view) => _view = view;

        private readonly ProductService _productService;

        public DiskWorkRecordViewModel()
        {
            // 设计时构造函数
        }

        public DiskWorkRecordViewModel(ProductService productService)
        {
            _productService = productService;

            // 初始化时间范围 - 默认查询最近7天
            StartTime = DateTime.Now.AddDays(-7).Date;
            EndTime = DateTime.Now.Date.AddDays(1).AddSeconds(-1);

            // 初始化分页设置
            CurrentPage = 1;
        }

        #region 属性

        [ObservableProperty] 
        private List<DiskWorkRecord> _allRecords = new List<DiskWorkRecord>(); // 所有记录

        [ObservableProperty] 
        private ObservableCollection<DiskWorkRecord> _records = new ObservableCollection<DiskWorkRecord>(); // 当前页记录

        [ObservableProperty] 
        private ObservableCollection<string> _alarmTypes = new ObservableCollection<string>();

        [ObservableProperty] 
        private string _selectedAlarmType = "全部";

        [ObservableProperty] 
        private DateTime _startTime = DateTime.Now.Date;

        [ObservableProperty] 
        private DateTime _endTime = DateTime.Now.AddDays(1).Date;

        [ObservableProperty] 
        private DateTime? _selectedDate = null;

        [ObservableProperty] 
        private string _pn = string.Empty; // 报警信息搜索

        // 分页相关属性
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PageInfo))]
        private int _currentPage = 1;

        [ObservableProperty] 
        private int _pageSize = 20;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PageInfo))]
        private int _totalCount = 0;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PageInfo))]
        private int _totalPages = 0;

        [ObservableProperty] 
        private bool _hasPreviousPage = false;

        [ObservableProperty] 
        private bool _hasNextPage = false;

        // 页面大小选项
        public List<int> PageSizeOptions { get; } = new List<int> { 10, 20, 50, 100, 200 };

        #endregion

        #region 计算属性

        public string PageInfo => $"第 {CurrentPage} 页，共 {TotalPages} 页，总计 {TotalCount} 条记录";

        #endregion

        #region 命令

        /// <summary>
        /// 查询命令
        /// </summary>
        [RelayCommand]
        private async Task QueryAsync()
        {
            try
            {
                Expression<Func<DiskWorkRecord, bool>> predicate = r => true;

                // 如果选择了特定日期，优先使用日期查询
                if (SelectedDate.HasValue)
                {
                    var dateStr = SelectedDate.Value.ToString("yyyy-MM-dd");
                    predicate = predicate.AndAlso(r => r.UseDateStr == dateStr);
                }
                else
                {
                    // 否则使用时间范围查询
                    predicate = predicate.AndAlso(r => 
                        r.FinishDate >= StartTime && r.FinishDate <= EndTime);
                }

                // 报警信息模糊搜索
                if (!string.IsNullOrWhiteSpace(Pn))
                {
                    predicate = predicate.AndAlso(r => r.Pn.Contains(Pn));
                }

                var result = await _productService.GetRecordsAsync(predicate);

                // 按时间倒序排列（最新的在前面）
                AllRecords = result.OrderByDescending(r => r.FinishDate).ToList();
                TotalCount = AllRecords.Count;
                TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);

                // 重置到第一页
                CurrentPage = 1;
                UpdatePagedRecords();
            }
            catch (Exception e)
            {
                // TODO: 添加日志记录和用户提示
                Console.WriteLine($"查询报警记录失败: {e.Message}");
            }
        }

        /// <summary>
        /// 清空查询结果
        /// </summary>
        [RelayCommand]
        private void Clear()
        {
            AllRecords.Clear();
            Records.Clear();
            TotalCount = 0;
            TotalPages = 0;
            CurrentPage = 1;
        }

        /// <summary>
        /// 重置筛选条件
        /// </summary>
        [RelayCommand]
        private void ResetFilters()
        {
            StartTime = DateTime.Now.AddDays(-7).Date;
            EndTime = DateTime.Now.Date.AddDays(1).AddSeconds(-1);
            SelectedDate = null;
            Pn = string.Empty;
        }

        /// <summary>
        /// 导出到Excel
        /// </summary>
        [RelayCommand]
        private void ExportExcel()
        {
            _view?.ExportToExcelAsync();
        }

        /// <summary>
        /// 查询今日报警
        /// </summary>
        [RelayCommand]
        private async Task QueryTodayAsync()
        {
            StartTime = DateTime.Now.Date;
            EndTime = DateTime.Now.Date.AddDays(1).AddSeconds(-1);
            SelectedDate = null;
            await QueryAsync();
        }

        /// <summary>
        /// 查询昨日报警
        /// </summary>
        [RelayCommand]
        private async Task QueryYesterdayAsync()
        {
            StartTime = DateTime.Now.AddDays(-1).Date;
            EndTime = DateTime.Now.Date.AddSeconds(-1);
            SelectedDate = null;
            await QueryAsync();
        }

        /// <summary>
        /// 查询本周报警
        /// </summary>
        [RelayCommand]
        private async Task QueryThisWeekAsync()
        {
            var today = DateTime.Now.Date;
            var dayOfWeek = (int)today.DayOfWeek;
            dayOfWeek = dayOfWeek == 0 ? 7 : dayOfWeek; // 周日为0，调整为7
            
            StartTime = today.AddDays(1 - dayOfWeek);
            EndTime = DateTime.Now;
            SelectedDate = null;
            await QueryAsync();
        }

        // 分页命令
        [RelayCommand]
        private void GoToFirstPage()
        {
            if (CurrentPage != 1)
            {
                CurrentPage = 1;
                UpdatePagedRecords();
            }
        }

        [RelayCommand]
        private void GoToPreviousPage()
        {
            if (HasPreviousPage)
            {
                CurrentPage--;
                UpdatePagedRecords();
            }
        }

        [RelayCommand]
        private void GoToNextPage()
        {
            if (HasNextPage)
            {
                CurrentPage++;
                UpdatePagedRecords();
            }
        }

        [RelayCommand]
        private void GoToLastPage()
        {
            if (CurrentPage != TotalPages && TotalPages > 0)
            {
                CurrentPage = TotalPages;
                UpdatePagedRecords();
            }
        }

        [RelayCommand]
        private void GoToPage()
        {
            if (CurrentPage >= 1 && CurrentPage <= TotalPages)
            {
                UpdatePagedRecords();
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 更新页面大小时触发
        /// </summary>
        partial void OnPageSizeChanged(int value)
        {
            if (value > 0)
            {
                TotalPages = (int)Math.Ceiling((double)TotalCount / value);
                if (CurrentPage > TotalPages)
                {
                    CurrentPage = TotalPages > 0 ? TotalPages : 1;
                }
                UpdatePagedRecords();
            }
        }

        /// <summary>
        /// 当前页变化时触发
        /// </summary>
        partial void OnCurrentPageChanged(int value)
        {
            HasPreviousPage = value > 1;
            HasNextPage = value < TotalPages;
        }

        /// <summary>
        /// 更新分页记录
        /// </summary>
        private void UpdatePagedRecords()
        {
            if (AllRecords == null || AllRecords.Count == 0)
            {
                Records.Clear();
                return;
            }

            var startIndex = (CurrentPage - 1) * PageSize;
            var pagedRecords = Enumerable.Take(Enumerable.Skip<DiskWorkRecord>(AllRecords, startIndex), (int)PageSize).ToList();

            Records.Clear();
            foreach (var record in pagedRecords)
            {
                Records.Add(record);
            }

            // 更新分页状态
            HasPreviousPage = CurrentPage > 1;
            HasNextPage = CurrentPage < TotalPages;
        }

        #endregion
    }
}

