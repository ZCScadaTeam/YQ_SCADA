using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using NLog;

namespace DiskSortMachine.APP.Views.Curves.logger;
public partial class UserLogViewModel:ViewModelBase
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
    private readonly ObservableCollection<LogItem> _logItems = new ();
    
    public IReadOnlyList<LogItem> LogItems => _filteredItems;
    
    private LogLevel _filterLevel = LogLevel.Trace;
    public LogLevel FilterLevel
    {
        get => _filterLevel;
        set
        {
            SetProperty(ref _filterLevel, value);
            UpdateFilteredItems();
        }
    }
    
    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set
        {
            SetProperty(ref _searchText, value);
            UpdateFilteredItems();
        }
    }
    [RelayCommand]
    public void Clear()
    {
        _logItems.Clear();
        _filteredItems.Clear();
    }

    public void Addlog(string message, LogLevel level)
    {
        var item = new LogItem(message, level);
        
        // 确保在 UI 线程上操作 ObservableCollection
        Dispatcher.UIThread.Post(() =>
        {
            if (_logItems.Count >= MaxLogCount)
                _logItems.RemoveAt(0);
            
            _logItems.Add(item);

            if (ShouldInclude(item))
                _filteredItems.Add(item);
            
            NewLogAdd?.Invoke();
        });
    }
    private void UpdateFilteredItems()
    {
        // 确保在 UI 线程上操作 ObservableCollection
        Dispatcher.UIThread.Post(() =>
        {
            _filteredItems.Clear();
            foreach (var item in _logItems)
            {
                if (ShouldInclude(item))
                    _filteredItems.Add(item);
            }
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
    public UserLogViewModel()
    {
        ViewModelTarget.UserLogViewModelInstance = this;
    }
}