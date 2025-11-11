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
    private string _type = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _name = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _pN = string.Empty;

    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _spec1 = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private int _qTY = 0;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _vC = string.Empty;

    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _datecode = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _lotNo = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _realno = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _msd = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _lot= string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _expdatecode = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _bincode = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string _xout = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string reelno = string.Empty;
    
    [property:SugarColumn(IsNullable = true)]
    [ObservableProperty]
    private string oldreelno = string.Empty;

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