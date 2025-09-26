using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;

namespace DiskSortMachine.APP.Models;

[SugarTable]
public partial class SubDiskData: ObservableObject,IDbModel
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int ID
    {
        get; set;
    }
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _name = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _pN = string.Empty;

    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _dC = string.Empty;

    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private int _qTY = 0;

    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _vC = string.Empty;

    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _po = string.Empty;

    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _lotNo = string.Empty;

    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _codeId = string.Empty;
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _mSD = string.Empty;
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _type= string.Empty;
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private short x_qTY = 0;
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _cavity = string.Empty;
    
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _bin = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _mPN = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string masterCode = string.Empty;

    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty] private int masterId;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string barcode;//条码内容
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string useDateStr = string.Empty;

    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty] private DateTime finishDate;
}