using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models.Enums;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 报警记录数据模型 - 用于数据采集平台
/// </summary>
[SugarTable("AlarmRecords")]
public partial class AlarmRecord : ObservableObject, IDbModel
{
    /// <summary>
    /// 主键ID
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int ID { get; set; }

    // ==================== PLC信息 ====================
    
    /// <summary>
    /// PLC名称
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(100)")]
    [ObservableProperty]
    private string _plcName = string.Empty;

    /// <summary>
    /// PLC IP地址
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(50)")]
    [ObservableProperty]
    private string _plcIpAddress = string.Empty;

    // ==================== 报警信息 ====================
    
    /// <summary>
    /// 报警地址
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(100)")]
    [ObservableProperty]
    private string _alarmAddress = string.Empty;

    /// <summary>
    /// 报警代码
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(50)")]
    [ObservableProperty]
    private string _alarmCode = string.Empty;

    /// <summary>
    /// 报警描述
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(500)")]
    [ObservableProperty]
    private string _alarmDescription = string.Empty;

    /// <summary>
    /// 报警级别（1-低，2-中，3-高，4-严重）
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private int _alarmLevel = 2;

    /// <summary>
    /// 报警类别
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(100)")]
    [ObservableProperty]
    private string _alarmCategory = string.Empty;

    // ==================== 状态信息 ====================
    
    /// <summary>
    /// 是否激活
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private bool _isActive = false;

    /// <summary>
    /// 激活时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _activationTime = DateTime.Now;

    /// <summary>
    /// 解除时间
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private DateTime? _deactivationTime = null;

    /// <summary>
    /// 持续时间（秒）
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private int _duration = 0;

    // ==================== MES同步状态 ====================
    
    /// <summary>
    /// 是否已同步到MES
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private bool _isSyncedToMes = false;

    /// <summary>
    /// MES同步时间
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private DateTime? _mesSyncTime = null;

    /// <summary>
    /// MES同步重试次数
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private int _mesSyncRetries = 0;

    // ==================== 审计字段 ====================
    
    /// <summary>
    /// 创建时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _createTime = DateTime.Now;

    /// <summary>
    /// 更新时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _updateTime = DateTime.Now;

    // ==================== 兼容旧字段（保留用于向后兼容） ====================
    
    /// <summary>
    /// 报警日期字符串 (yyyy-MM-dd) - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(20)")]
    [ObservableProperty]
    private string _alarmDateStr = string.Empty;

    /// <summary>
    /// 报警时间 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private DateTime _alarmTime=DateTime.Now;

    /// <summary>
    /// 报警信息 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(500)")]
    [ObservableProperty]
    private string _alarmMessage = string.Empty;

    /// <summary>
    /// 报警类型 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private AlarmType? _alarmType = null;

    /// <summary>
    /// 报警类型显示名称（用于界面显示）
    /// </summary>
    [SugarColumn(IsIgnore = true)]
    public string AlarmTypeDisplay => AlarmType?.ToString() ?? string.Empty;

    /// <summary>
    /// 是否已处理 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private bool _isHandled = false;

    /// <summary>
    /// 处理时间 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private DateTime? _handleTime = null;

    /// <summary>
    /// 处理人 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(50)")]
    [ObservableProperty]
    private string _handlePerson = string.Empty;

    /// <summary>
    /// 处理备注 - 兼容旧版本
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(500)")]
    [ObservableProperty]
    private string _handleRemark = string.Empty;
}

