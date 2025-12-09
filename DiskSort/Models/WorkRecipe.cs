using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views;
using ZC.IOC;

namespace DiskSortMachine.APP.Models;

public partial class WorkRecipe:ObservableObject
{
    /// <summary>
    /// 产品配方名称
    /// </summary>
    [ObservableProperty]
    private string name;
    
    /// <summary>
    /// 产品料号
    /// </summary>
    [ObservableProperty]
    private List<string> pnList;
    
    /// <summary>
    /// 料宽
    /// </summary>
    [ObservableProperty] private float liaoKuan;

    /// <summary>
    /// 孔距
    /// </summary>
    [ObservableProperty] private float kongJu;
    
    /// <summary>
    /// 每颗料孔数
    /// </summary>
    [ObservableProperty] private float kongShu;

    /// <summary>
    /// 分盘颗数
    /// </summary>
    [ObservableProperty] private float keShu;
    
    
    /// <summary>
    /// 物料厚度
    /// </summary>
    [ObservableProperty] private float houDu;
    
    public WorkRecipe()
    {
       
    }

}