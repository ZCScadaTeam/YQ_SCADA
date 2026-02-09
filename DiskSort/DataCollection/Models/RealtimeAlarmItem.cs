using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// 实时报警项 - 用于UI显示
/// </summary>
public partial class RealtimeAlarmItem : ObservableObject
{
    /// <summary>
    /// PLC名称
    /// </summary>
    [ObservableProperty]
    private string _plcName = string.Empty;

    /// <summary>
    /// 报警地址
    /// </summary>
    [ObservableProperty]
    private string _alarmAddress = string.Empty;

    /// <summary>
    /// 报警描述
    /// </summary>
    [ObservableProperty]
    private string _alarmDescription = string.Empty;

    /// <summary>
    /// 报警级别（1-低，2-中，3-高，4-严重）
    /// </summary>
    [ObservableProperty]
    private int _alarmLevel = 2;

    /// <summary>
    /// 报警类别
    /// </summary>
    [ObservableProperty]
    private string _alarmCategory = string.Empty;

    /// <summary>
    /// 是否激活
    /// </summary>
    [ObservableProperty]
    private bool _isActive = false;

    /// <summary>
    /// 激活时间
    /// </summary>
    [ObservableProperty]
    private DateTime _activationTime = DateTime.Now;

    /// <summary>
    /// 解除时间
    /// </summary>
    [ObservableProperty]
    private DateTime? _deactivationTime = null;

    /// <summary>
    /// 最后更新时间
    /// </summary>
    [ObservableProperty]
    private DateTime _lastUpdateTime = DateTime.Now;

    /// <summary>
    /// 持续时间（秒）
    /// </summary>
    public int Duration
    {
        get
        {
            if (IsActive)
            {
                return (int)(DateTime.Now - ActivationTime).TotalSeconds;
            }
            else if (DeactivationTime.HasValue)
            {
                return (int)(DeactivationTime.Value - ActivationTime).TotalSeconds;
            }
            return 0;
        }
    }

    /// <summary>
    /// 状态键（用于唯一标识）
    /// </summary>
    public string StateKey => $"{PlcName}_{AlarmAddress}";

    /// <summary>
    /// 刷新持续时间显示
    /// </summary>
    public void RefreshDuration()
    {
        OnPropertyChanged(nameof(Duration));
    }
}
