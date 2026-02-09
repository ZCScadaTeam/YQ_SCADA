using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 报警状态缓存数据模型 - 用于检测报警状态变化
/// </summary>
[SugarTable("AlarmStateCache")]
public partial class AlarmStateCache : ObservableObject, IDbModel
{
    /// <summary>
    /// 主键 (格式: PlcName_Address)
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, ColumnDataType = "varchar(200)")]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// PLC名称
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(100)")]
    [ObservableProperty]
    private string _plcName = string.Empty;

    /// <summary>
    /// 报警地址
    /// </summary>
    [property: SugarColumn(IsNullable = false, ColumnDataType = "varchar(100)")]
    [ObservableProperty]
    private string _address = string.Empty;

    /// <summary>
    /// 是否激活
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private bool _isActive = false;

    /// <summary>
    /// 最后变化时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _lastChangeTime = DateTime.Now;

    /// <summary>
    /// 更新时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _updateTime = DateTime.Now;
}
