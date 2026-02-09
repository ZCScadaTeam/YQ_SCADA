using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// PLC设备状态记录数据模型
/// </summary>
[SugarTable("PlcStatusRecords")]
public partial class PlcStatusRecord : ObservableObject, IDbModel
{
    /// <summary>
    /// 主键ID
    /// </summary>
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int ID { get; set; }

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

    /// <summary>
    /// 是否在线
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private bool _isOnline = false;

    /// <summary>
    /// 最后通信时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _lastCommunicationTime = DateTime.Now;

    /// <summary>
    /// 活动报警数量
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private int _activeAlarmCount = 0;

    /// <summary>
    /// 状态数据（JSON格式）
    /// </summary>
    [property: SugarColumn(IsNullable = true, ColumnDataType = "text")]
    [ObservableProperty]
    private string _statusData = string.Empty;

    /// <summary>
    /// 记录时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _recordTime = DateTime.Now;
}
