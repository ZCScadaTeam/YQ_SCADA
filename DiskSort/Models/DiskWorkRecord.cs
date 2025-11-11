using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

[SugarTable]
public partial class DiskWorkRecord
    : ObservableObject,IDbModel
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int ID
    {
        get; set;
    }
    
 
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string useDateStr = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string opUser = string.Empty;


    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private int _totalCount = 0;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private int useCount = 0;
    
    /// <summary>
    /// 剩余数量
    /// </summary>
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private int leftCount = 0;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty] private DateTime finishDate;
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _formulaName = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _pn = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string masterBarcode;//母盘条码内容
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string subBarcode;//子盘条码内容
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string newMasterBarcode;//新母盘条码内容
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _lotNo = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _lot = string.Empty;
}