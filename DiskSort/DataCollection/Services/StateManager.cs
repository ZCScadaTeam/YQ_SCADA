using System.Collections.Concurrent;
using DiskSortMachine.APP.Models;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// 状态管理器 - 管理报警状态并检测状态变化
/// </summary>
public class StateManager
{
    private readonly ConcurrentDictionary<string, AlarmState> _alarmStates;
    private readonly DatabaseService _databaseService;
    private readonly AppLogger _logger;

    public StateManager(
        DatabaseService databaseService,
        [Inject(Name = "StateManager")] AppLogger logger)
    {
        _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _alarmStates = new ConcurrentDictionary<string, AlarmState>();
    }

    /// <summary>
    /// 从数据库加载最后已知的报警状态
    /// </summary>
    public async Task LoadLastStatesAsync()
    {
        try
        {
            _logger.Info("开始从数据库加载报警状态缓存...");

            var caches = await _databaseService.GetAllAlarmStateCachesAsync();

            foreach (var cache in caches)
            {
                var key = GetStateKey(cache.PlcName, cache.Address);
                var state = new AlarmState
                {
                    PlcName = cache.PlcName,
                    Address = cache.Address,
                    IsActive = cache.IsActive,
                    LastChangeTime = cache.LastChangeTime
                };

                _alarmStates[key] = state;
            }

            _logger.Info($"从数据库加载报警状态完成: 共 {caches.Count} 条记录");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "从数据库加载报警状态失败");
            throw;
        }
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
                (_, existingState) =>
                {
                    existingState.IsActive = isActive;
                    existingState.LastChangeTime = now;
                    return existingState;
                });
        }

        _logger.Debug($"更新报警状态: PLC={plcName}, 数量={newStates.Count}");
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
    /// 持久化状态到数据库
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <param name="states">状态字典</param>
    public async Task PersistStatesToDatabaseAsync(string plcName, Dictionary<string, bool> states)
    {
        try
        {
            var caches = new List<AlarmStateCache>();
            var now = DateTime.Now;

            foreach (var kvp in states)
            {
                var cache = new AlarmStateCache
                {
                    PlcName = plcName,
                    Address = kvp.Key,
                    IsActive = kvp.Value,
                    LastChangeTime = now,
                    UpdateTime = now
                };

                caches.Add(cache);
            }

            if (caches.Count > 0)
            {
                await _databaseService.UpsertAlarmStateCachesBatchAsync(caches);
                _logger.Debug($"持久化报警状态到数据库: PLC={plcName}, 数量={caches.Count}");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"持久化报警状态到数据库失败: PLC={plcName}");
            // 不抛出异常，避免影响主流程
        }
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
