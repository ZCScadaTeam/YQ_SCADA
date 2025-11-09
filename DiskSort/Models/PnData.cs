using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

[SugarTable]
public partial class PnData : ObservableObject, IDbModel
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int ID { get; set; }

    [property: SugarColumn(IsNullable = true)] [ObservableProperty]
    private string _formula = string.Empty;
    
    [property: SugarColumn(IsNullable = true)] [ObservableProperty]
    private string _pn;
    
    /// <summary>
    /// 创建时间
    /// </summary>
    [property: SugarColumn(IsNullable = false)]
    [ObservableProperty]
    private DateTime _createTime = DateTime.Now;
}