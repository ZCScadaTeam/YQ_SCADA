using System.Collections.ObjectModel;
using System.Linq.Expressions;
using AppZC.MgnDu.Core.Extensions;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Config;
using DiskSortMachine.APP.Views.Dialogs;
using Ursa.Controls;

namespace DiskSortMachine.APP.Views.Query
{
    /// <summary>
    /// 报警记录查询ViewModel
    /// </summary>
    public partial class PnViewModel : ViewModelBase
    {
        private PnQueryPage? _view;
        public void AttachView(Query.PnQueryPage view) => _view = view;

        private readonly PnDbService _dbService;
        
        private PnAddViewModel _addViewModel;

        public PnViewModel()
        {
            // 设计时构造函数
        }

        public PnViewModel(PnDbService dbService,
            PnAddViewModel addViewModel)
        {
            _addViewModel = addViewModel;
            _dbService = dbService;
            
            // 初始化时间范围 - 默认查询最近7天
            StartTime = DateTime.Now.AddDays(-7).Date;
            EndTime = DateTime.Now.Date.AddDays(1).AddSeconds(-1);

            // 初始化分页设置
            CurrentPage = 1;
        }

        #region 属性

        [ObservableProperty] 
        private List<PnData> _allRecords = new List<PnData>(); // 所有记录

        [ObservableProperty] 
        private ObservableCollection<PnData> _records = new ObservableCollection<PnData>(); // 当前页记录

        [ObservableProperty] 
        private ObservableCollection<string> _formulas = new ObservableCollection<string>();

        [ObservableProperty] 
        private string _selectedFormulaName = "";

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
        private async Task QueryLatestAsync()
        {
            try
            {
                Expression<Func<PnData, bool>> predicate = r => true;
                
                // 报警信息模糊搜索
                if (!string.IsNullOrWhiteSpace(Pn))
                {
                    predicate = predicate.AndAlso(r => r.Pn.Contains(Pn));
                }
              
                var result = await _dbService.GetRecordsAsync(predicate);

                // 按时间倒序排列（最新的在前面）
                AllRecords = result.OrderByDescending(r => r.CreateTime).ToList();
                TotalCount = AllRecords.Count;
                TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);

                // 重置到第一页
                CurrentPage = 1;
                UpdatePagedRecords();
            }
            catch (Exception e)
            {
                // TODO: 添加日志记录和用户提示
                Console.WriteLine($"查询Pn维护记录失败: {e.Message}");
            }
        }

        /// <summary>
        /// 查询命令
        /// </summary>
        [RelayCommand]
        private async Task QueryAsync()
        {
            try
            {
                Expression<Func<PnData, bool>> predicate = r => true;
                
                // 报警信息模糊搜索
                if (!string.IsNullOrWhiteSpace(Pn))
                {
                    predicate = predicate.AndAlso(r => r.Pn.Contains(Pn));
                }

                var result = await _dbService.GetRecordsAsync(predicate);

                // 按时间倒序排列（最新的在前面）
                AllRecords = result.OrderByDescending(r => r.CreateTime).ToList();
                TotalCount = AllRecords.Count;
                TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);

                // 重置到第一页
                CurrentPage = 1;
                UpdatePagedRecords();
            }
            catch (Exception e)
            {
                // TODO: 添加日志记录和用户提示
                Console.WriteLine($"查询Pn维护记录失败: {e.Message}");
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
        /// 删除选中项
        /// </summary>
        [RelayCommand]
        private void Remove()
        {
           
        }
        
        /// <summary>
        /// 添加料号
        /// </summary>
        [RelayCommand]
        private async Task Add()
        {
            try
            {
                // 请求管理员权限（使用静态方法，可从ViewModel调用）
                var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("操作需要管理员权限");
        
                if (!hasPermission)
                {
                    await MessageDialogExtensions.ShowWarningAsync("权限验证失败，操作已取消");
                    return;
                }
                //弹框  输入料号和对应的配方
                var options = new DialogOptions()
                {
                    Title = "",
                    ShowInTaskBar = true,
                    IsCloseButtonVisible = false,
                    StartupLocation = WindowStartupLocation.CenterScreen,
                    CanDragMove = true,
                    CanResize = false,
                };
                var vm =_addViewModel;
                var showCustomModal = await Dialog.ShowCustomModal<PnAddDialog, PnAddViewModel, object>(
                    vm,
                    options: options);
                if (vm.IsAddOK)
                {
                    MainWindow.ShowToast("添加成功!",NotificationType.Success);
                    await QueryAsync();
                }
            }
            catch (Exception e)
            {
               
            }
        }

        /// <summary>
        /// 导出到Excel
        /// </summary>
        [RelayCommand]
        private void ExportExcel()
        {
            _view?.ExportToExcelAsync();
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
            var pagedRecords = AllRecords.Skip(startIndex).Take(PageSize).ToList();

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

