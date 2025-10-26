using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models.Enums;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 报警记录数据模型
/// </summary>
[SugarTable("AlarmRecords")]
public partial class AlarmRecord : ObservableObject, IDbModel
{
    /// <summary>
    /// 主键ID
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int ID { get; set; }

    /// <summary>
    /// 报警日期字符串 (yyyy-MM-dd)
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(20)")]
    [ObservableProperty]
    private string _alarmDateStr = string.Empty;

    /// <summary>
    /// 报警时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _alarmTime = DateTime.Now;

    /// <summary>
    /// 报警信息
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(500)")]
    [ObservableProperty]
    private string _alarmMessage = string.Empty;

    /// <summary>
    /// 报警类型
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private AlarmType _alarmType = AlarmType.其他报警;

    /// <summary>
    /// 报警类型显示名称（用于界面显示）
    /// </summary>
    [SugarColumn(IsIgnore = true)]
    public string AlarmTypeDisplay => AlarmType.ToString();

    /// <summary>
    /// 报警级别（可选：1-低，2-中，3-高，4-严重）
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private int _alarmLevel = 2;

    /// <summary>
    /// 是否已处理
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private bool _isHandled = false;

    /// <summary>
    /// 处理时间
    /// </summary>
    [property: SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private DateTime? _handleTime = null;

    /// <summary>
    /// 处理人
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(50)")]
    [ObservableProperty]
    private string _handlePerson = string.Empty;

    /// <summary>
    /// 处理备注
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "varchar(500)")]
    [ObservableProperty]
    private string _handleRemark = string.Empty;

    /// <summary>
    /// 创建时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _createTime = DateTime.Now;
}

