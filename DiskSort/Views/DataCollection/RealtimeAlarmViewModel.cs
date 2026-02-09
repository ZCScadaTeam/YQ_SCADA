using System.Collections.ObjectModel;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSort.DataCollection.Models;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Models;
using DiskSortMachine.APP.DataCollection.Services;
using INET.Tools;
using ZC.IOC;
using Timer = System.Timers.Timer;

namespace DiskSortMachine.APP.Views.DataCollection;

/// <summary>
/// 实时报警视图ViewModel
/// </summary>
public partial class RealtimeAlarmViewModel : ViewModelBase
{
    private readonly StateManager _stateManager;
    private readonly AlarmCollectorService _alarmCollectorService;
    private readonly AppLogger _logger;
    private readonly Timer _refreshTimer;
    private const int MaxDisplayCount = 100;
    private const int RefreshIntervalSeconds = 1;

    [ObservableProperty]
    private ObservableCollection<RealtimeAlarmItem> _alarmRecords = new();

    [ObservableProperty]
    private int _totalAlarmCount = 0;

    [ObservableProperty]
    private int _activeAlarmCount = 0;

    [ObservableProperty]
    private DateTime _lastRefreshTime = DateTime.Now;

    [ObservableProperty]
    private bool _isAutoRefreshEnabled = true;

    public RealtimeAlarmViewModel()
    {
        // 设计时构造函数
        _stateManager = null!;
        _alarmCollectorService = null!;
        _logger = null!;
        _refreshTimer = null!;
    }

    public RealtimeAlarmViewModel(
        StateManager stateManager,
        AlarmCollectorService alarmCollectorService,
        [Inject(Name = "RealtimeAlarm")] AppLogger logger)
    {
        _stateManager = stateManager;
        _alarmCollectorService = alarmCollectorService;
        _logger = logger;

        // 不在构造时加载报警配置，延迟到第一次使用时加载
        // LoadAlarmDefinitions();

        // 订阅状态变化事件
        _stateManager.AlarmStateChanged += OnAlarmStateChanged;

        // 初始化定时器（用于刷新持续时间）
        _refreshTimer = new Timer(RefreshIntervalSeconds * 1000);
        _refreshTimer.Elapsed += OnRefreshTimerElapsed;
        _refreshTimer.AutoReset = true;

        // 初始加载数据
        _ = LoadAlarmsAsync();

        // 启动自动刷新
        if (IsAutoRefreshEnabled)
        {
            _refreshTimer.Start();
        }
    }


    /// <summary>
    /// 报警状态变化事件处理
    /// </summary>
    private void OnAlarmStateChanged(object? sender, AlarmStateChangedEventArgs e)
    {
        // 在UI线程更新
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            try
            {
                var key = $"{e.PlcName}_{e.Address}";
                _logger.Debug($"收到报警状态变化: PLC={e.PlcName}, 地址={e.Address}, 新状态={e.NewState}");
                
                var existingItem = AlarmRecords.FirstOrDefault(r => r.StateKey == key);

                if (e.NewState) // 激活
                {
                    if (existingItem == null)
                    {
                        // 创建新的报警项
                        var newItem = CreateAlarmItem(e.PlcName, e.Address, true, e.ChangeTime);
                        
                        _logger.Debug($"创建新报警项: PLC={e.PlcName}, 地址={e.Address}, 描述={newItem.AlarmDescription}");
                        
                        // 插入到列表开头
                        AlarmRecords.Insert(0, newItem);

                        // 限制显示数量
                        while (AlarmRecords.Count > MaxDisplayCount)
                        {
                            AlarmRecords.RemoveAt(AlarmRecords.Count - 1);
                        }
                    }
                    else
                    {
                        // 更新现有项
                        existingItem.IsActive = true;
                        existingItem.ActivationTime = e.ChangeTime;
                        existingItem.DeactivationTime = null;
                        existingItem.LastUpdateTime = e.ChangeTime;
                    }
                }
                else // 解除
                {
                    if (existingItem != null)
                    {
                        // 报警解除时，从列表中移除
                        AlarmRecords.Remove(existingItem);
                        _logger.Debug($"报警解除，已从列表移除: PLC={e.PlcName}, 地址={e.Address}");
                    }
                }

                // 更新统计
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "处理报警状态变化失败");
            }
        });
    }

    /// <summary>
    /// 创建报警项
    /// </summary>
    private RealtimeAlarmItem CreateAlarmItem(string plcName, string address, bool isActive, DateTime time)
    {
        var key = $"{plcName}_{address}";
        _logger.Debug($"查找报警定义: PLC={plcName}, 地址={address}");
        
        // 直接从AlarmCollectorService查询报警定义
        AlarmDefinition? definition = null;
        var plcConfigs = _alarmCollectorService.GetPlcAlarmConfigs();
        
        if (plcConfigs.TryGetValue(plcName, out var alarms))
        {
            definition = alarms.FirstOrDefault(a => a.CustomAddress == address);
            
            if (definition != null)
            {
                _logger.Debug($"找到报警定义: PLC={plcName}, 地址={address}, 描述={definition.Description}");
            }
            else
            {
                _logger.Warn($"未找到报警定义: PLC={plcName}, 地址={address}, 该PLC共有 {alarms.Count} 条配置");
            }
        }
        else
        {
            _logger.Warn($"未找到PLC配置: {plcName}");
        }

        return new RealtimeAlarmItem
        {
            PlcName = plcName,
            AlarmAddress = address,
            AlarmDescription = definition?.Description ?? "未知报警",
            AlarmLevel = definition?.Level ?? 2,
            AlarmCategory = definition?.Category ?? "",
            IsActive = isActive,
            ActivationTime = time,
            DeactivationTime = isActive ? null : time,
            LastUpdateTime = time
        };
    }

    /// <summary>
    /// 定时器触发刷新（用于更新持续时间）
    /// </summary>
    private void OnRefreshTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        if (IsAutoRefreshEnabled)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                LastRefreshTime = DateTime.Now;
                // 触发持续时间属性更新
                foreach (var item in AlarmRecords)
                {
                    item.RefreshDuration();
                }
            });
        }
    }

    /// <summary>
    /// 加载报警数据
    /// </summary>
    [RelayCommand]
    private async Task LoadAlarmsAsync()
    {
        try
        {
            await Task.Run(() =>
            {
                // 从StateManager获取所有报警状态
                var allStates = _stateManager.GetAllAlarms();

                // 更新UI（需要在UI线程）
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    AlarmRecords.Clear();

                    // 按最后变化时间倒序排列
                    var sortedStates = allStates
                        .OrderByDescending(s => s.LastChangeTime)
                        .Take(MaxDisplayCount);

                    foreach (var state in sortedStates)
                    {
                        var item = CreateAlarmItem(
                            state.PlcName,
                            state.Address,
                            state.IsActive,
                            state.LastChangeTime);

                        AlarmRecords.Add(item);
                    }

                    UpdateStatistics();
                    LastRefreshTime = DateTime.Now;
                });
            });

            _logger.Debug($"实时报警界面刷新完成，显示 {AlarmRecords.Count} 条记录");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "加载实时报警数据失败");
        }
    }

    /// <summary>
    /// 更新统计信息
    /// </summary>
    private void UpdateStatistics()
    {
        TotalAlarmCount = AlarmRecords.Count;
        ActiveAlarmCount = AlarmRecords.Count(r => r.IsActive);
    }

    /// <summary>
    /// 切换自动刷新
    /// </summary>
    [RelayCommand]
    private void ToggleAutoRefresh()
    {
        IsAutoRefreshEnabled = !IsAutoRefreshEnabled;

        if (IsAutoRefreshEnabled)
        {
            _refreshTimer.Start();
            _logger.Info("实时报警自动刷新已启用");
        }
        else
        {
            _refreshTimer.Stop();
            _logger.Info("实时报警自动刷新已禁用");
        }
    }

    /// <summary>
    /// 手动刷新
    /// </summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadAlarmsAsync();
    }

    /// <summary>
    /// 清空显示
    /// </summary>
    [RelayCommand]
    private void Clear()
    {
        AlarmRecords.Clear();
        TotalAlarmCount = 0;
        ActiveAlarmCount = 0;
        _logger.Info("实时报警显示已清空");
    }

    /// <summary>
    /// 获取报警级别颜色
    /// </summary>
    public static string GetAlarmLevelColor(int level)
    {
        return level switch
        {
            1 => "#17a2b8", // 低级 - 青色
            2 => "#ffc107", // 中级 - 黄色
            3 => "#fd7e14", // 高级 - 橙色
            4 => "#dc3545", // 严重 - 红色
            _ => "#6c757d"  // 未知 - 灰色
        };
    }

    /// <summary>
    /// 获取报警级别文本
    /// </summary>
    public static string GetAlarmLevelText(int level)
    {
        return level switch
        {
            1 => "低级",
            2 => "中级",
            3 => "高级",
            4 => "严重",
            _ => "未知"
        };
    }

    /// <summary>
    /// 获取报警状态颜色
    /// </summary>
    public static string GetAlarmStatusColor(bool isActive)
    {
        return isActive ? "#dc3545" : "#28a745"; // 激活-红色，解除-绿色
    }

    /// <summary>
    /// 获取报警状态文本
    /// </summary>
    public static string GetAlarmStatusText(bool isActive)
    {
        return isActive ? "激活" : "解除";
    }

    /// <summary>
    /// 清理资源
    /// </summary>
    public void Dispose()
    {
        _stateManager.AlarmStateChanged -= OnAlarmStateChanged;
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
    }
}
