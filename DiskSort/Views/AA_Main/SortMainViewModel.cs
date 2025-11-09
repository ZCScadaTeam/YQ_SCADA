using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.SystemConfig;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class SortMainViewModel : ViewModelBase
{
    [ObservableProperty]
    private LogViewModel _curLogViewModel;
    
    [ObservableProperty]
    private SystemConfigViewModel _curSystemConfigViewModel;
    
    [ObservableProperty]
    private DataRecordViewModel _curDataRecordViewModel;
    
    [ObservableProperty]
    private Printer.ProductConfigViewModel _curProductConfigViewModel;
    
    [ObservableProperty]
    private PlcSignalViewModel _curPlcSignalViewModel;
    
    [ObservableProperty]
    private ModelSelectorViewModel _curModelSelectorViewModel;
    
    
    [NotifyPropertyChangedFor(nameof(CurMainContent))]
    [ObservableProperty]
    private object curMainViewModel;
    
    [ObservableProperty]
    private Views.AA_Main.AutoTestViewModel _curAutoTestViewModel;
    
    [ObservableProperty]
    private AlarmRecordViewModel _curAlarmRecordViewModel;
    
    [ObservableProperty]
    private MesModeViewModel _curMesModeViewModel;
    
    [ObservableProperty]
    private PnViewModel _curPnViewModel;
	
    public object CurMainContent
    {
        get
        {
            var vm = CurMainViewModel;
            return vm switch
            {
                Views.AA_Main.AutoTestViewModel => CurAutoTestViewModel,
                LogViewModel =>CurLogViewModel,
                SystemConfigViewModel=>CurSystemConfigViewModel,
                Printer.ProductConfigViewModel =>CurProductConfigViewModel,
                DataRecordViewModel =>CurDataRecordViewModel,
                PlcSignalViewModel =>CurPlcSignalViewModel,
                AlarmRecordViewModel=>CurAlarmRecordViewModel,
                MesModeViewModel=>CurMesModeViewModel,
                PnViewModel=>CurPnViewModel,
                _ => CurAutoTestViewModel
            };
        }
    }
    
    public SortMainViewModel()
    {
      
    }
    
    public SortMainViewModel(
        Views.AA_Main.AutoTestViewModel  autoTestViewModel,
        LogViewModel logViewModel,
        SystemConfigViewModel systemConfigViewModel,
        DataRecordViewModel  dataRecordViewModel,
        Printer.ProductConfigViewModel productConfigViewModel,
        PlcSignalViewModel plcSignalViewModel,
        AlarmRecordViewModel alarmRecordViewModel,
        MesModeViewModel mesModeViewModel,
        PnViewModel pnViewModel
        )
    {
        CurPnViewModel = pnViewModel;
        CurAlarmRecordViewModel = alarmRecordViewModel;
        CurDataRecordViewModel = dataRecordViewModel;
        CurLogViewModel = logViewModel;
        CurAutoTestViewModel = autoTestViewModel;
        CurSystemConfigViewModel = systemConfigViewModel;
       CurProductConfigViewModel = productConfigViewModel;
       CurPlcSignalViewModel = plcSignalViewModel;
       CurMesModeViewModel = mesModeViewModel;
    }

    [RelayCommand]
    public void ShowMainPage()
    {
        CurMainViewModel = CurAutoTestViewModel;
    }
    
    
    [RelayCommand]
    public void ShowLogPage()
    {
        CurMainViewModel = CurLogViewModel;
    }
    
    [RelayCommand]
    public void ShowSystemConfigPage()
    {
        CurMainViewModel = CurSystemConfigViewModel;
    }
    
    [RelayCommand]
    public void ShowPlcIOPage()
    {
        CurMainViewModel = CurPlcSignalViewModel;
    }
    
    [RelayCommand]
    public void ShowDataRecordPage()
    {
        CurMainViewModel = CurDataRecordViewModel;
    }
    
    [RelayCommand]
    public void ShowProdConfigPage()
    {
        CurMainViewModel = CurProductConfigViewModel;
    }
    
    [RelayCommand]
    public void ShowAlarmPage()
    {
        CurMainViewModel = CurAlarmRecordViewModel;
    }
    
    [RelayCommand]
    public void ShowMesPage()
    {
        CurMainViewModel = CurMesModeViewModel;
    }
    
    [RelayCommand]
    public void ShowPnQueryPage()
    {
        CurMainViewModel = CurPnViewModel;
    }
}
