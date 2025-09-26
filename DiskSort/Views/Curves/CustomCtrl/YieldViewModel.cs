using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class YieldViewModel:ViewModelBase
{
    [ObservableProperty] private int total = 0;
    
    [ObservableProperty] private int nGCount = 0;
    
    [ObservableProperty] private int oKCount = 0;
    
    
    [ObservableProperty]
    private float yield = 0;
    
    
    public YieldModel YieldModel { get; set; }

    [RelayCommand]
    private void ClearData()
    {
        Total = 0;
        NGCount = 0;
        OKCount = 0;
        Yield = 0;
        YieldModel = new YieldModel();
        YieldConfigManager.Save(YieldModel);
    }

    public YieldViewModel()
    {
        LoadData();
    }

    public void AddResult(bool isOK)
    {
        Total++;
        if (isOK)
        {
            OKCount++;
        }
        else
        {
            NGCount++;
        }

        if (Total==0)
        {
            Yield = 0;
        }
        else
        {
            Yield = (float)OKCount / (float)Total;
        }
        SaveData();
    }

    public void LoadData()
    {
        //从文件加载产量配置
        YieldModel= YieldConfigManager.Load();
        Total = YieldModel.Total;
        NGCount = YieldModel.NGCount;
        OKCount = YieldModel.OKCount;
        Yield = YieldModel.Yield;
    }

    public void SaveData()
    {
       //保存产量信息到文件
       YieldModel.Total = Total;
       YieldModel.OKCount = OKCount;
       YieldModel.NGCount = NGCount;
       YieldModel.Yield = Yield;
       YieldConfigManager.Save(YieldModel);
    }
}