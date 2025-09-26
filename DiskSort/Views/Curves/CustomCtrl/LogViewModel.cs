using System.Collections.ObjectModel;
using System.Windows.Input;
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
        if (_logItems.Count >= MaxLogCount)
            _logItems.RemoveAt(0);
        var item = new LogItem(message, level);
        _logItems.Add(item);

        if (ShouldInclude(item))
            _filteredItems.Add(item);
    }
    private void UpdateFilteredItems()
    {
        _filteredItems.Clear();
        foreach (var item in _logItems)
        {
            if (ShouldInclude(item))
                _filteredItems.Add(item);
        }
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