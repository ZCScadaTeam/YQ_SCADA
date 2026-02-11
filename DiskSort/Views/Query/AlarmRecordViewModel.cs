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
    public partial class AlarmRecordViewModel : ViewModelBase
    {
        private AlarmRecordQueryPage? _view;
        public void AttachView(AlarmRecordQueryPage view) => _view = view;

        private readonly DiskSortMachine.APP.DataCollection.Services.DatabaseService _databaseService;
        private readonly Scada.APP.DataCollection.Infrastructure.PlcConnectionPool _plcConnectionPool;

        public AlarmRecordViewModel()
        {
            // 设计时构造函数
        }

        public AlarmRecordViewModel(
            DiskSortMachine.APP.DataCollection.Services.DatabaseService databaseService,
            Scada.APP.DataCollection.Infrastructure.PlcConnectionPool plcConnectionPool)
        {
            _databaseService = databaseService;
            _plcConnectionPool = plcConnectionPool;
            
            // 初始化报警类型列表
            AlarmTypes = new ObservableCollection<string>(
                Enum.GetNames(typeof(AlarmType)).ToList()
            );
            AlarmTypes.Insert(0, "全部");
            SelectedAlarmType = "全部";

            // 从PlcConnectionPool动态加载PLC名称列表
            LoadPlcNames();

            // 初始化时间范围 - 默认查询最近7天
            StartTime = DateTime.Now.AddDays(-7).Date;
            EndTime = DateTime.Now.Date.AddDays(1).AddSeconds(-1);

            // 初始化分页设置
            CurrentPage = 1;
        }

        #region 属性

        [ObservableProperty] 
        private List<AlarmRecord> _allRecords = new List<AlarmRecord>(); // 所有记录

        [ObservableProperty] 
        private ObservableCollection<AlarmRecord> _records = new ObservableCollection<AlarmRecord>(); // 当前页记录

        [ObservableProperty] 
        private ObservableCollection<string> _alarmTypes = new ObservableCollection<string>();

        [ObservableProperty] 
        private string _selectedAlarmType = "全部";

        [ObservableProperty] 
        private ObservableCollection<string> _plcNames = new ObservableCollection<string>();

        [ObservableProperty] 
        private string _selectedPlcName = "全部";

        [ObservableProperty] 
        private DateTime _startTime = DateTime.Now.Date;

        [ObservableProperty] 
        private DateTime _endTime = DateTime.Now.AddDays(1).Date;

        [ObservableProperty] 
        private DateTime? _selectedDate = null;

        [ObservableProperty] 
        private string _alarmMessage = string.Empty; // 报警信息搜索

        [ObservableProperty] 
        private bool _isHandledFilter = false; // 是否只显示已处理

        [ObservableProperty] 
        private bool _isUnhandledFilter = false; // 是否只显示未处理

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
                DateTime startTime, endTime;

                // 如果选择了特定日期，优先使用日期查询
                if (SelectedDate.HasValue)
                {
                    startTime = SelectedDate.Value.Date;
                    endTime = startTime.AddDays(1).AddSeconds(-1);
                }
                else
                {
                    // 否则使用时间范围查询
                    startTime = StartTime;
                    endTime = EndTime;
                }

                // PLC名称筛选
                string? plcNameFilter = (SelectedPlcName == "全部" || string.IsNullOrWhiteSpace(SelectedPlcName)) 
                    ? null 
                    : SelectedPlcName;

                // 使用DatabaseService的查询方法
                var result = await _databaseService.GetAlarmRecordsByTimeRangeAsync(
                    startTime, 
                    endTime, 
                    plcName: plcNameFilter, 
                    pageIndex: 1, 
                    pageSize: 10000); // 先获取所有数据

                // 报警信息模糊搜索
                if (!string.IsNullOrWhiteSpace(AlarmMessage))
                {
                    result = result.Where(r => r.AlarmDescription.Contains(AlarmMessage)).ToList();
                }

                // 按时间倒序排列（最新的在前面）
                AllRecords = result.OrderByDescending(r => r.ActivationTime).ToList();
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
            SelectedAlarmType = "全部";
            SelectedPlcName = "全部";
            StartTime = DateTime.Now.AddDays(-7).Date;
            EndTime = DateTime.Now.Date.AddDays(1).AddSeconds(-1);
            SelectedDate = null;
            AlarmMessage = string.Empty;
            IsHandledFilter = false;
            IsUnhandledFilter = false;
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

        #region 公开方法

        /// <summary>
        /// 页面激活时调用 - 刷新PLC名称列表
        /// </summary>
        public void OnPageActivated()
        {
            LoadPlcNames();
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 从PlcConnectionPool加载PLC名称列表
        /// </summary>
        private void LoadPlcNames()
        {
            PlcNames = new ObservableCollection<string> { "全部" };
            
            var connections = _plcConnectionPool.GetAllConnections();
            foreach (var connection in connections)
            {
                PlcNames.Add(connection.Name);
            }
            
            SelectedPlcName = "全部";
        }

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
            var pagedRecords = Enumerable.Take(Enumerable.Skip<AlarmRecord>(AllRecords, startIndex), (int)PageSize).ToList();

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

