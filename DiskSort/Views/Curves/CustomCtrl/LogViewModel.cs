using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using INET.Tools;
using NLog;
using ZC.IOC;
namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;
public partial class LogViewModel:ViewModelBase
{
    public List<LogLevel> LogLevels { get; } = new()
    {
        LogLevel.Trace,
        LogLevel.Debug,
        LogLevel.Info,
        LogLevel.Warn,
        LogLevel.Error,
        LogLevel.Fatal
    };
    public Action NewLogAdd;

    private const int MaxLogCount = 200;
    
    private readonly AppLogger _logger;
    
    private readonly ObservableCollection<LogItem> _filteredItems = new();
    private readonly List<LogItem> _logItems = new(); // 改用List提升性能
    
    public IReadOnlyList<LogItem> LogItems => _filteredItems;
    
    private LogLevel _filterLevel = LogLevel.Trace;
    public LogLevel FilterLevel
    {
        get => _filterLevel;
        set
        {
            SetProperty(ref _filterLevel, value);
            UpdateFilteredItemsAsync(); // 异步更新
        }
    }
    
    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set
        {
            SetProperty(ref _searchText, value);
            UpdateFilteredItemsAsync(); // 异步更新
        }
    }
    
    // 防抖定时器
    private DispatcherTimer? _filterDebounceTimer;
    private bool _isUpdating = false;
    
    [RelayCommand]
    public void Clear()
    {
        lock (_logItems)
        {
            _logItems.Clear();
        }
        
        Dispatcher.UIThread.Post(() =>
        {
            _filteredItems.Clear();
        });
    }

    public void Addlog(string message, LogLevel level)
    {
        var item = new LogItem(message, level);
        
        // 先在后台线程处理数据
        lock (_logItems)
        {
            if (_logItems.Count >= MaxLogCount)
                _logItems.RemoveAt(0);
            
            _logItems.Add(item);
        }
        
        // 只有符合过滤条件的才添加到UI
        if (ShouldInclude(item))
        {
            // 使用InvokeAsync降低优先级，避免阻塞UI
            Dispatcher.UIThread.InvokeAsync(() =>
            {
                // 同样需要限制过滤后的集合大小
                if (_filteredItems.Count >= MaxLogCount)
                    _filteredItems.RemoveAt(0);
                    
                _filteredItems.Add(item);
                NewLogAdd?.Invoke();
            }, DispatcherPriority.Background);
        }
    }
    
    /// <summary>
    /// 异步更新过滤项（带防抖）
    /// </summary>
    private void UpdateFilteredItemsAsync()
    {
        // 防抖：300ms内多次调用只执行最后一次
        if (_filterDebounceTimer == null)
        {
            _filterDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(300)
            };
            _filterDebounceTimer.Tick += (s, e) =>
            {
                _filterDebounceTimer.Stop();
                DoUpdateFilteredItems();
            };
        }
        
        _filterDebounceTimer.Stop();
        _filterDebounceTimer.Start();
    }
    
    /// <summary>
    /// 执行过滤更新（优化版）
    /// </summary>
    private void DoUpdateFilteredItems()
    {
        if (_isUpdating) return;
        _isUpdating = true;
        
        // 在后台线程准备数据
        Task.Run(() =>
        {
            List<LogItem> itemsToShow;
            lock (_logItems)
            {
                // 创建副本避免锁定时间过长
                itemsToShow = _logItems.Where(ShouldInclude).ToList();
            }
            
            // 在UI线程更新集合（批量操作）
            Dispatcher.UIThread.InvokeAsync(() =>
            {
                try
                {
                    _filteredItems.Clear();
                    
                    // 批量添加
                    foreach (var item in itemsToShow)
                    {
                        _filteredItems.Add(item);
                    }
                }
                finally
                {
                    _isUpdating = false;
                }
            }, DispatcherPriority.Background);
        });
    }
    
    private bool ShouldInclude(LogItem item)
    {
        if (item.Level.Ordinal < FilterLevel.Ordinal)
            return false;
        if (!string.IsNullOrWhiteSpace(SearchText) &&
            !item.FormattedMessage.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            return false;
        return true;
    }
    public LogViewModel()
    {
        ViewModelTarget.LogViewModelInstance = this;
    }
}