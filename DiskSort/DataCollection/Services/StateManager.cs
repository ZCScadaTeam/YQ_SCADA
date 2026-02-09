using System.Collections.Concurrent;
using DiskSortMachine.APP.Models;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// 状态管理器 - 管理报警状态并检测状态变化（仅内存缓存）
/// </summary>
public class StateManager
{
    private readonly ConcurrentDictionary<string, AlarmState> _alarmStates;
    private readonly AppLogger _logger;

    /// <summary>
    /// 报警状态变化事件
    /// </summary>
    public event EventHandler<AlarmStateChangedEventArgs>? AlarmStateChanged;

    public StateManager([Inject(Name = "StateManager")] AppLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _alarmStates = new ConcurrentDictionary<string, AlarmState>();
    }

    /// <summary>
    /// 初始化状态管理器（仅内存，无需从数据库加载）
    /// </summary>
    public Task InitializeAsync()
    {
        _logger.Info("状态管理器初始化完成（内存模式）");
        return Task.CompletedTask;
    }

    /// <summary>
    /// 检测报警状态变化
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <param name="currentStates">当前状态字典 (地址 -> 状态)</param>
    /// <returns>状态变化列表</returns>
    public List<AlarmChange> DetectChanges(string plcName, Dictionary<string, bool> currentStates)
    {
        var changes = new List<AlarmChange>();
        var now = DateTime.Now;

        foreach (var kvp in currentStates)
        {
            var address = kvp.Key;
            var currentState = kvp.Value;
            var key = GetStateKey(plcName, address);

            // 获取先前状态
            var previousState = _alarmStates.TryGetValue(key, out var state) ? state.IsActive : false;

            // 检测状态变化
            if (currentState != previousState)
            {
                var change = new AlarmChange
                {
                    PlcName = plcName,
                    Address = address,
                    OldState = previousState,
                    NewState = currentState,
                    ChangeTime = now
                };

                changes.Add(change);

                _logger.Info($"检测到报警状态变化: PLC={plcName}, 地址={address}, {previousState} -> {currentState}");
            }
        }

        return changes;
    }

    /// <summary>
    /// 更新报警状态
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <param name="newStates">新状态字典 (地址 -> 状态)</param>
    public void UpdateStates(string plcName, Dictionary<string, bool> newStates)
    {
        var now = DateTime.Now;

        foreach (var kvp in newStates)
        {
            var address = kvp.Key;
            var isActive = kvp.Value;
            var key = GetStateKey(plcName, address);

            // 获取旧状态
            var oldState = _alarmStates.TryGetValue(key, out var existingState) ? existingState.IsActive : false;

            // 更新或添加状态
            _alarmStates.AddOrUpdate(
                key,
                // 添加新状态
                _ => new AlarmState
                {
                    PlcName = plcName,
                    Address = address,
                    IsActive = isActive,
                    LastChangeTime = now
                },
                // 更新现有状态
                (_, state) =>
                {
                    state.IsActive = isActive;
                    state.LastChangeTime = now;
                    return state;
                });

            // 如果状态发生变化，触发事件
            if (oldState != isActive)
            {
                OnAlarmStateChanged(new AlarmStateChangedEventArgs
                {
                    PlcName = plcName,
                    Address = address,
                    OldState = oldState,
                    NewState = isActive,
                    ChangeTime = now
                });
            }
        }

        //_logger.Debug($"更新报警状态: PLC={plcName}, 数量={newStates.Count}");
    }

    /// <summary>
    /// 触发报警状态变化事件
    /// </summary>
    protected virtual void OnAlarmStateChanged(AlarmStateChangedEventArgs e)
    {
        AlarmStateChanged?.Invoke(this, e);
    }

    /// <summary>
    /// 获取当前状态
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <param name="address">报警地址</param>
    /// <returns>当前状态，如果不存在则返回false</returns>
    public bool GetCurrentState(string plcName, string address)
    {
        var key = GetStateKey(plcName, address);
        return _alarmStates.TryGetValue(key, out var state) && state.IsActive;
    }

    /// <summary>
    /// 获取指定PLC的所有状态
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <returns>状态字典 (地址 -> 状态)</returns>
    public Dictionary<string, bool> GetPlcStates(string plcName)
    {
        var states = new Dictionary<string, bool>();

        foreach (var kvp in _alarmStates)
        {
            if (kvp.Value.PlcName == plcName)
            {
                states[kvp.Value.Address] = kvp.Value.IsActive;
            }
        }

        return states;
    }

    /// <summary>
    /// 获取所有激活的报警
    /// </summary>
    /// <returns>激活的报警状态列表</returns>
    public List<AlarmState> GetActiveAlarms()
    {
        return _alarmStates.Values
            .Where(s => s.IsActive)
            .ToList();
    }

    /// <summary>
    /// 获取所有报警状态（包括激活和未激活）
    /// </summary>
    /// <returns>所有报警状态列表</returns>
    public List<AlarmState> GetAllAlarms()
    {
        return _alarmStates.Values.ToList();
    }

    /// <summary>
    /// 清除指定PLC的所有状态
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    public void ClearPlcStates(string plcName)
    {
        var keysToRemove = _alarmStates
            .Where(kvp => kvp.Value.PlcName == plcName)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in keysToRemove)
        {
            _alarmStates.TryRemove(key, out _);
        }

        _logger.Info($"清除PLC状态: PLC={plcName}, 数量={keysToRemove.Count}");
    }

    /// <summary>
    /// 生成状态键
    /// </summary>
    private string GetStateKey(string plcName, string address)
    {
        return $"{plcName}_{address}";
    }
}

/// <summary>
/// 报警状态
/// </summary>
public class AlarmState
{
    /// <summary>
    /// PLC名称
    /// </summary>
    public string PlcName { get; set; } = string.Empty;

    /// <summary>
    /// 报警地址
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// 是否激活
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 最后变化时间
    /// </summary>
    public DateTime LastChangeTime { get; set; }
}

/// <summary>
/// 报警状态变化
/// </summary>
public class AlarmChange
{
    /// <summary>
    /// PLC名称
    /// </summary>
    public string PlcName { get; set; } = string.Empty;

    /// <summary>
    /// 报警地址
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// 报警描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 旧状态
    /// </summary>
    public bool OldState { get; set; }

    /// <summary>
    /// 新状态
    /// </summary>
    public bool NewState { get; set; }

    /// <summary>
    /// 变化时间
    /// </summary>
    public DateTime ChangeTime { get; set; }

    /// <summary>
    /// 是否为激活事件
    /// </summary>
    public bool IsActivation => !OldState && NewState;

    /// <summary>
    /// 是否为解除事件
    /// </summary>
    public bool IsDeactivation => OldState && !NewState;
}

/// <summary>
/// 报警状态变化事件参数
/// </summary>
public class AlarmStateChangedEventArgs : EventArgs
{
    /// <summary>
    /// PLC名称
    /// </summary>
    public string PlcName { get; set; } = string.Empty;

    /// <summary>
    /// 报警地址
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// 旧状态
    /// </summary>
    public bool OldState { get; set; }

    /// <summary>
    /// 新状态
    /// </summary>
    public bool NewState { get; set; }

    /// <summary>
    /// 变化时间
    /// </summary>
    public DateTime ChangeTime { get; set; }

    /// <summary>
    /// 是否为激活事件
    /// </summary>
    public bool IsActivation => !OldState && NewState;

    /// <summary>
    /// 是否为解除事件
    /// </summary>
    public bool IsDeactivation => OldState && !NewState;
}
