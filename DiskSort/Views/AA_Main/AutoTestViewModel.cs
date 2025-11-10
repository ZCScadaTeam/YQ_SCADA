using System.Collections.ObjectModel;
using Avalonia.Media;
using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Serives;
using DiskSortMachine.APP.UIInterface;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Dialogs;
using INET.Tools;
using SqlSugar;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 手动模式 ViewModel
/// </summary>
public partial class AutoTestViewModel : BaseModeViewModel
{
    #region 手动模式特有的界面数据绑定
    
    [ObservableProperty]
    private InputSelectorViewModel _inputSelectorViewModel;
    
    #endregion
    public AutoTestViewModel()
    {
    }
    
    public AutoTestViewModel(
       [Inject(Name = "主界面")] AppLogger logger,
        LogViewModel logViewModel,
        InputSelectorViewModel inputSelectorViewModel,
        ModelSelectorViewModel modelSelectorViewModel,
        DeviceStateViewModel deviceStateViewModel,
        MainPlcService plcService,
        SortDeviceService sortDeviceService,
        SubPrintService  subPrintService,
        MasterPrintService masterPrintService,
        ProductService productService,
        ISqlSugarClient dbClient
    ) : base(logger, logViewModel, modelSelectorViewModel, deviceStateViewModel, 
             plcService, sortDeviceService, subPrintService, masterPrintService, productService, dbClient)
    {
        InputSelectorViewModel = inputSelectorViewModel;
        InputSelectorViewModel.OnInputBarcodeFinish += InputSelectorViewModelOnOnInputBarcodeFinish;
     
       async void InputSelectorViewModelOnOnInputBarcodeFinish(string code)
        {
            try
            {
                _logger.Info($"输入条码:[{code}] 长度:[{code.Length}]");
                ClearSubDataSafe();
                IsScanCheckOK = false;
                //解析条码
                string[] strings = code.Replace(" ", "").Split("|");
                if (strings.Length == 12)
                {
                    PN= strings[0];
                    /*if (CurFormula.WorkFormula.Pn!="" && CurFormula.WorkFormula.Pn!=PN)
                    {
                        //InputSelectorViewModel.BarcodeColor = Brushes.Red;
                        InputSelectorViewModel.Err = "NG";
                        InputSelectorViewModel.IsError = true;
                        _logger.Warn($"料号不匹配\n当前:[{PN}]\n配方:[{CurFormula.WorkFormula.Pn}]");
                        await MessageDialogExtensions.ShowErrorAsync($"料号不匹配\n当前:[{PN}]\n配方:[{CurFormula.WorkFormula.Pn}]");
                        return;
                    }*/
                    DC= strings[1];
                    Int16.TryParse(strings[2] ,out var num) ;
                    QTY = num;
                    VC = strings[3];
                    Po= strings[4];
                    LotNo =strings[5];
                    CodeId = strings[6];
                    Type = strings[7];
                    Cavity = strings[8];
                    Bin = strings[9];
                    Int16.TryParse(strings[10] ,out var xqtyNum) ;
                    X_qTY = xqtyNum;
                    MSD = strings[11];
                    IsScanCheckOK = true;
                    InputSelectorViewModel.Err = "OK";
                    InputSelectorViewModel.IsError = false;
                    //当前扫码母盘信息
                    CurMasterDiskData = new MasterDiskData();
                    CurMasterDiskData.Barcode = code;
                    CurMasterDiskData.Bin = Bin;
                    CurMasterDiskData.Cavity = Cavity;
                    CurMasterDiskData.DC = DC;
                    CurMasterDiskData.LotNo = LotNo;
                    CurMasterDiskData.MPN = MPN;
                    CurMasterDiskData.MSD = MSD;
                    CurMasterDiskData.PN = PN;
                    CurMasterDiskData.Po = Po;
                    CurMasterDiskData.QTY = QTY;
                    CurMasterDiskData.Type = Type;
                    CurMasterDiskData.VC = VC;
                    CurMasterDiskData.X_qTY = X_qTY;
                    CurMasterDiskData.MPN = MPN;
                    CurMasterDiskData.CodeId = CodeId;
                    //Code ID 去子盘表里面查询生产记录信息 把信息还原出来
                    var rows =await  _productService.GetRecordsAsync<SubDiskData>(r => r.MasterCode == CodeId);
                    if (rows != null || rows.Count > 0)
                    {
                        //rows = rows.OrderBy(r=>r.ID).ToList();
                        //之前的记录 把它加载出来
                        foreach (var row in rows)
                        {
                            AddSubDataSafe(row);
                        }
                    }
                    if (plcService.IsConnected)
                    {
                        await plcService.WriteMasterCountAsync( CurMasterDiskData.QTY);
                    }
                    //InputSelectorViewModel.BarcodeColor = Brushes.Green;
                }
                else
                {
                    InputSelectorViewModel.Err = "NG";
                    InputSelectorViewModel.InputText = "";
                    //InputSelectorViewModel.Barcode = "";
                    InputSelectorViewModel.IsError = true;
                    //InputSelectorViewModel.BarcodeColor = Brushes.Red;
                    //MainWindow.ShowToast("条码格式错误",NotificationType.Error);
                    if (plcService.IsConnected)
                    {
                        await plcService.WriteMasterCountAsync(0);
                    }
                    await MessageDialogExtensions.ShowErrorAsync("条码格式错误");
                }
            }
            catch (Exception e)
            {
                InputSelectorViewModel.InputText = "";
                InputSelectorViewModel.Barcode = "";
                InputSelectorViewModel.IsError = true;
                _logger.Error($"扫码解析异常:{e.Message}\n{e.StackTrace}");
                MainWindow.ShowToast($"扫码解析异常:{e.Message}",NotificationType.Error);
            }
        }
        _sortDeviceService.isCanWork = true;
        // 注意：事件订阅由 UnifiedModeViewModel 统一管理，不在这里订阅
    }

    [RelayCommand]
    private void CopyTestBarcode()
    {
        InputSelectorViewModel.InputText = "604-46919-A|20250730|3000|1008765|4502424557|MMAA|604-46919-A20250730000040|NA|NA|NA||MSD1";
    }

    [RelayCommand]
    private void MasterPrint()
    {
        if (InputSelectorViewModel.IsError || InputSelectorViewModel.Barcode=="")
        {
            MainWindow.ShowToast($"请先扫码获取信息",NotificationType.Error);
            return;
        }
        if (CurMasterDiskData==null)
        {
            MainWindow.ShowToast($"选择母盘数据为空",NotificationType.Error);
        }
        else
        {
            _masterPrintService.IsNeedPrint = true;
            //当前母盘扫码信息绑定界面数据:
            CurMasterDiskData.QTY = QTY;
            CurMasterDiskData.Bin = Bin;
            CurMasterDiskData.Cavity = Cavity;
            CurMasterDiskData.CodeId = CodeId;
            CurMasterDiskData.DC = DC;
            CurMasterDiskData.LotNo = LotNo;
           // CurMasterDiskData.MPN = MPN;
            CurMasterDiskData.MSD = MSD;
            CurMasterDiskData.PN = PN;
            CurMasterDiskData.Po = Po;
            CurMasterDiskData.Type = Type;
            CurMasterDiskData.VC = VC;
            CurMasterDiskData.X_qTY = X_qTY;
            bool flag = _masterPrintService.PrintByData(CurMasterDiskData);
            if (flag==false)
            {
                MainWindow.ShowToast("母盘打印失败",NotificationType.Error);
            }
            else
            {
                MainWindow.ShowToast("母盘打印成功",NotificationType.Success);
            }
        }
    }
    [RelayCommand]
    private void RePrint(SubDiskData  item)
    {
        _logger?.Info($"RePrint方法被调用，参数: {(item == null ? "null" : item.PN)}");
        if (item==null)
        {
            MainWindow.ShowToast($"选择数据为空",NotificationType.Error);
        }
        else
        {
            MainWindow.ShowToast($"开始补打: {item.PN}", NotificationType.Information);
            _subPrintService.PrintByData(item);
        }
    }

    [RelayCommand]
    private void Clear()
    {
        BarcodeInput = string.Empty;
        PN = string.Empty;
        DC = string.Empty;
        QTY =0;
        VC = string.Empty;
        Po = string.Empty;
        LotNo = string.Empty;
        CodeId = string.Empty;
        MSD = string.Empty;
        Type = string.Empty;
        X_qTY = 0;
        Cavity = string.Empty;
        MPN = string.Empty;
        _logger?.Info("清除所有输入数据");
    }

    /// <summary>
    /// 母盘回收
    /// </summary>
    [RelayCommand]
    private async Task MasterRecycleAsync()
    {
        try
        {
            if (_sortDeviceService.PlcState==PlcStateEnum.Warning)
            {
                MainWindow.ShowToast($"PLC报警中,回收失败",NotificationType.Error);
                return;
            }
            await plcService.WriteMasterRecycleAsync(1);
            MainWindow.ShowToast($"发送回收指令完成",NotificationType.Success);
            _logger.Info($"发送母盘回收指令完成");
        }
        catch (Exception e)
        {
            MainWindow.ShowToast($"写入母盘回收指令异常:{e.Message}",NotificationType.Error);
            _logger?.Error($"写入母盘回收指令异常:{e.Message},异常堆栈:\n{e.StackTrace}");
        }
    }
    
    /// <summary>
    /// 确认开始按钮
    /// </summary>
    [RelayCommand]
    private async Task SendCountAsync()
    {
        try
        {
            if (IsScanCheckOK==false)
            {
                MainWindow.ShowToast($"扫码信息异常",NotificationType.Error);
                return;
            }
            if (CurMasterDiskData.QTY< QuantityCount)
            {
                MainWindow.ShowToast($"主盘剩余数量:[{CurMasterDiskData.QTY}]<[{QuantityCount}]",NotificationType.Error);
                return;
            }
            if (QuantityCount>0)
            {
                await plcService.WriteSubCountAsync(QuantityCount);
            }
            if (_sortDeviceService.PlcState==PlcStateEnum.Warning)
            {
                MainWindow.ShowToast($"PLC报警中,禁止启动",NotificationType.Error);
                return;
            }
            bool result = await ChangePartNo();
            if (result == false)
            {
                return;
            }
            await plcService.WriteAllowStartAsync();//写允许启动信号

            int remainCount = CurMasterDiskData.QTY - QuantityCount;
            if (remainCount<QuantityCount || IsNeedRecycle)
            {
                //剩料不足，需要收料
                _logger.Info("发送收料信号");
                await plcService.WriteMasterRecycleAsync(1);// 写1 卷料
            }
            else
            {
                await plcService.WriteMasterRecycleAsync(2);// 写2 不卷料
            }
            float totalHoles  = CurFormula.WorkFormula.KongShu * QuantityCount;//4112
            if (totalHoles <= 0)
            {
                MainWindow.ShowToast($"总孔数为0",NotificationType.Error);
                return;
            }
            float totalLength = CurFormula.WorkFormula.LiaoKuan * QuantityCount ;//4110
            //
            if (totalLength <= 0)
            {
                MainWindow.ShowToast($"总长度为0",NotificationType.Error);
                return;
            }
            
            await plcService.WriteFloatAsync(PlcFormulaAddr.TotalLength, totalLength);
            await plcService.WriteFloatAsync(PlcFormulaAddr.TotalHoles, totalHoles);
            
            _logger.Info($"下发任务: 总个数:[{QuantityCount}] 总长度:[{totalLength:F2}] 总孔数:[{totalHoles:F2}]");
        }
        catch (Exception e)
        {
            MainWindow.ShowToast($"写入异常:{e.Message}",NotificationType.Error);
            _logger?.Error($"写入子盘数量异常:{e.Message},异常堆栈:\n{e.StackTrace}");
        }
    }
} 