using System.Collections.ObjectModel;
using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Serives;
using DiskSortMachine.APP.UIInterface;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using SqlSugar;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 模式基类 ViewModel，包含公共逻辑和事件处理
/// </summary>
public abstract partial class BaseModeViewModel : ViewModelBase, IAutoTestUiUpdater
{
    #region 公共界面数据绑定
    
    [ObservableProperty]
    private bool _isShowMasterPrint = true;
    
    [ObservableProperty]
    private bool _isMesMode = false;
    
    [ObservableProperty]
    private bool _isManualMode = false;
    
    
    [ObservableProperty]
    private bool _isQtyEnable = true;
    
    [ObservableProperty]
    private DeviceStateViewModel _curDeviceStateViewModel;
    
    [ObservableProperty]
    private LogViewModel _logViewModel;

    [ObservableProperty]
    private short quantityCount;

    [ObservableProperty]
    private int _curFinishCount = 0;
    
    [ObservableProperty]
    private string barcodeInput = string.Empty;

    [ObservableProperty]
    private string _pN = string.Empty;

    [ObservableProperty]
    private string _spec1 = string.Empty;

    [ObservableProperty]
    private short _qTY = 0;

    [ObservableProperty]
    private string _vC = string.Empty;

    [ObservableProperty]
    private string _lot = string.Empty;

    [ObservableProperty]
    private string _lotNo = string.Empty;

    [ObservableProperty]
    private string _reelno = string.Empty;
    
    [ObservableProperty]
    private string totalBarcode = string.Empty;
    
    [ObservableProperty]
    private string _datecode = string.Empty;
    
    [ObservableProperty]
    private string expdatecode = string.Empty;
    
    [ObservableProperty]
    private string _xout = string.Empty;
    
    [ObservableProperty]
    private string _bincode = string.Empty;
    
    [ObservableProperty]
    private string _msd = string.Empty;
    
    [ObservableProperty]
    private SubDiskData _curMasterDiskData = new SubDiskData();
    
    [ObservableProperty]
    private ObservableCollection<SubDiskData> masterDataList;
    
    [ObservableProperty]
    private ObservableCollection<SubDiskData> subDataList = new();
    
    [ObservableProperty]
    private ModelSelectorViewModel _modelSelectorViewModel;

    [ObservableProperty]
    private bool isScanCheckOK = false;

    [ObservableProperty]
    private bool isNeedRecycle = false;
    
    [ObservableProperty]
    private Formula curFormula;
    
    #endregion
    
    public AutoTestUiProxy? UiProxy { get; protected set; }
    
    #region 公共服务注入
    
    protected readonly MainPlcService plcService;
    protected readonly SortDeviceService _sortDeviceService;
    protected readonly SubPrintService _subPrintService;
    protected readonly MasterPrintService _masterPrintService;
    protected readonly ProductService _productService;
    protected readonly ISqlSugarClient _dbClient;
    protected readonly AppLogger _logger;
    
    #endregion
    
    /// <summary>
    /// 是否已订阅事件
    /// </summary>
    private bool _isEventsSubscribed = false;
    
    protected BaseModeViewModel()
    {
    }
    
    protected BaseModeViewModel(
        [Inject(Name = "主界面")] AppLogger logger,
        LogViewModel logViewModel,
        ModelSelectorViewModel modelSelectorViewModel,
        DeviceStateViewModel deviceStateViewModel,
        MainPlcService plcService,
        SortDeviceService sortDeviceService,
        SubPrintService subPrintService,
        MasterPrintService masterPrintService,
        ProductService productService,
        ISqlSugarClient dbClient)
    {
        _logger = logger;
        _dbClient = dbClient;
        _productService = productService;
        _sortDeviceService = sortDeviceService;
        _masterPrintService = masterPrintService;
        _subPrintService = subPrintService;
        CurDeviceStateViewModel = deviceStateViewModel;
        ModelSelectorViewModel = modelSelectorViewModel;
        CurFormula = ModelSelectorViewModel.Selectedformula;
        LogViewModel = logViewModel;
        this.plcService = plcService;
        
        // 注意：不在构造函数中订阅事件，由 UnifiedModeViewModel 统一管理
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
    /// 订阅事件（只订阅一次）
    /// </summary>
    public void SubscribeEvents()
    {
        if (_isEventsSubscribed)
        {
            return;
        }
        
        ModelSelectorViewModel.ModelChanged += ModelSelectorViewModelOnModelChanged;
        ModelSelectorViewModel.SelectedModelUpdated += ModelSelectorViewModelOnSelectedModelUpdated;
        _sortDeviceService.OnSubFinished += SortDeviceServiceOnOnSubFinished;
        _sortDeviceService.OnSubCountChanged += SortDeviceServiceOnOnSubCountChanged;
        
        _isEventsSubscribed = true;
    }
    
    /// <summary>
    /// 取消订阅事件
    /// </summary>
    public void UnsubscribeEvents()
    {
        if (!_isEventsSubscribed)
        {
            return;
        }
        
        ModelSelectorViewModel.ModelChanged -= ModelSelectorViewModelOnModelChanged;
        ModelSelectorViewModel.SelectedModelUpdated -= ModelSelectorViewModelOnSelectedModelUpdated;
        _sortDeviceService.OnSubFinished -= SortDeviceServiceOnOnSubFinished;
        _sortDeviceService.OnSubCountChanged -= SortDeviceServiceOnOnSubCountChanged;
        
        _isEventsSubscribed = false;
    }
    
    #region 公共事件处理（相同逻辑）
    
    /// <summary>
    /// 子盘数量变化事件处理（公共逻辑）
    /// </summary>
    private void SortDeviceServiceOnOnSubCountChanged(int count)
    {
        CurFinishCount = count;
    }
    
    /// <summary>
    /// 配方更新事件处理（公共逻辑）
    /// </summary>
    private async void ModelSelectorViewModelOnSelectedModelUpdated(Formula obj)
    {
        try
        {
            await ChangePartNo();
        }
        catch (Exception e)
        {
            _logger.Error($"配方更新异常:[{e.Message}],\n异常堆栈:{e.StackTrace}");
            MainWindow.ShowToast($"配方更新异常:[{e.Message}]", NotificationType.Error);
        }
    }
    
    /// <summary>
    /// 型号变化事件处理（公共逻辑）
    /// </summary>
    private async void ModelSelectorViewModelOnModelChanged(Formula formula)
    {
        CurFormula = formula;
        await ChangePartNo();
    }
    
    /// <summary>
    /// 切换型号（公共逻辑）
    /// </summary>
    protected async Task<bool> ChangePartNo(bool showDialog = false)
    {
        try
        {
            if (CurFormula == null)
            {
                MainWindow.ShowToast($"型号数据为空", NotificationType.Error);
                return false;
            }
            
            await plcService.WritePartNoAsync(CurFormula.PlcPartNo);
            // 写入工艺配方参数
            float[] arr = new float[5];
            arr[0] = CurFormula.WorkFormula.LiaoKuan;
            arr[1] = CurFormula.WorkFormula.KongJu;
            arr[2] = CurFormula.WorkFormula.KongShu;
            arr[3] = CurFormula.WorkFormula.KeShu;
            arr[4] = CurFormula.WorkFormula.HouDu;
            await plcService.WriteWorkParamArrAsync(PlcFormulaAddr.LiaoKuan, arr);
            if (showDialog)
            {
                MainWindow.ShowToast($"参数下发成功:[{CurFormula.PlcPartNo}]");
            }
          
            return true;
        }
        catch (Exception e)
        {
            _logger.Error($"型号切换异常:[{e.Message}],\n异常堆栈:{e.StackTrace}");
            MainWindow.ShowToast($"型号切换异常:[{e.Message}]", NotificationType.Error);
            return false;
        }
    }
    
    #endregion
    
    #region 虚方法 - 子类可以重写特定逻辑
    
    /// <summary>
    /// 子盘作业完成事件处理（子类可以重写）
    /// </summary>
    protected virtual async void SortDeviceServiceOnOnSubFinished()
    {
        try
        {
            _logger.Info($"收到子盘作业完成");
            
            // 读取完成数量，计算
            short count = (short)Math.Round(plcService.Data.CurFinishCount);
            var finishCount = count;
            
            // 处理子盘数据（公共逻辑）
            /*SubDiskData data = ParseSubDiskData(subPrintInfo);
            ProcessSubDiskData(data);
            ProcessSubDiskData();*/
            
            // 子类可以重写此方法添加特定逻辑
            //await OnSubFinishedCustom(diskData);
        }
        catch (Exception e)
        {
            _logger.Error($"处理子盘作业完成异常:{e.Message},\n异常堆栈:{e.StackTrace}");
        }
    }
    
    /// <summary>
    /// 子盘作业完成的自定义处理（子类重写）
    /// </summary>
    protected virtual async Task PrintAndSave(PrintConfigDto subData,PrintConfigDto masterData)
    {
        _logger.Debug("开始调度打印...");
        var taskA = Task.Run( () =>
        {
            _subPrintService.IsNeedPrint = true;
            _subPrintService.PrintByMes(subData);
            _logger.Debug("子盘打印完成");
        });

      var  taskB = Task.Run( () =>
      {
          _masterPrintService.IsNeedPrint = true;
          _masterPrintService.PrintByMes(masterData);
          _logger.Debug("新母盘打印完成");
      });
        await Task.WhenAll(taskA, taskB);
        _logger.Debug("两个打印完成!!!");
        // 默认实现：打印和保存
        /*_subPrintService.IsNeedPrint = true;
        _subPrintService.PrintByMes(subData);
        _masterPrintService.IsNeedPrint = true;
        _masterPrintService.PrintByMes(masterData);*/
        
        /*await Task.Run(async () =>
        {
            await _productService.SaveRecordAsync(diskData);
            await _productService.SaveRecordAsync(CurMasterDiskData);
        });*/
        
        await plcService.WriteMasterCountAsync((short)CurMasterDiskData.QTY);
    }
    
    /// <summary>
    /// 子盘作业完成的自定义处理（子类重写）
    /// </summary>
    protected virtual async Task OnSubFinishedCustom(PrintConfigDto diskData)
    {
        // 默认实现：打印和保存
        _subPrintService.IsNeedPrint = true;
        _subPrintService.PrintByMes(diskData);
        
        /*await Task.Run(async () =>
        {
            await _productService.SaveRecordAsync(diskData);
            await _productService.SaveRecordAsync(CurMasterDiskData);
        });*/
        
        await plcService.WriteMasterCountAsync((short)CurMasterDiskData.QTY);
    }
    
    /*/// <summary>
    /// 创建子盘数据（公共逻辑）
    /// </summary>
    protected SubDiskData CreateSubDiskData(int finishCount)
    {
        var diskData = new SubDiskData();
        diskData.PN = PN;
        diskData.Bin = Bin;
        diskData.Cavity = Cavity;
        diskData.DC = DC;
        diskData.FinishDate = DateTime.Now;
        diskData.QTY = finishCount;
        diskData.Po = Po;
        diskData.LotNo = LotNo;
        diskData.Type = Type;
        diskData.Cavity = Cavity;
        diskData.MSD = MSD;
        diskData.MasterCode = CodeId;
        diskData.VC = VC;
        diskData.MPN = MPN;
        diskData.UseDateStr = DateTime.Now.ToString("yyyyMMdd");
        diskData.X_qTY = X_qTY;
        
        // 生成唯一ID
        if (_subPrintService.Barcode != null) 
            diskData.CodeId = _subPrintService.Barcode;
        string codeId = _subPrintService.GetCodeID(diskData);
        if (!string.IsNullOrEmpty(codeId))
        {
            diskData.CodeId = codeId;
        }
        
        return diskData;
    }*/

    public SubDiskData ParseSubDiskData(PrintConfigDto subData)
    {
        SubDiskData data = new SubDiskData();
        data.Msd =subData.MSD;
        data.Reelno = subData.ReelNo;
        data.Bincode =subData.BinCode;
        data.Datecode = subData.DateCode;
        data.Xout = subData.Xout;
        data.Expdatecode = subData.ExpDateCode;
        data.LotNo = subData.LotNo;
        data.PN = subData.PN;
        data.Spec1 = subData.Spec1;
        data.Lot=subData.Lot;
        data.VC = subData.VC;
        data.Reelno = subData.ReelNo;
        return data;
    }

    /// <summary>
    /// 处理子盘数据（公共逻辑）
    /// </summary>
    protected void ProcessSubDiskData(SubDiskData data)
    {
        AddSubDataSafe(data);
        short leftQty = (short)(CurMasterDiskData.QTY - data.QTY);
        CurMasterDiskData.QTY = leftQty;
        QTY = leftQty;
        
        if (CurMasterDiskData.QTY <= 0)
        {
            CurMasterDiskData.QTY = 0;
            CurMasterDiskData.FinishDate = DateTime.Now;
        }
    }
    
    #endregion
    
    #region 公共方法
    
    public void AddSubDataSafe(SubDiskData item)
    {
        //Dispatcher.UIThread.Post(() => SubDataList.Insert(0, item));
    }
    
    public void ClearSubDataSafe()
    {
        Dispatcher.UIThread.Post(() => SubDataList.Clear());
    }
    
    #endregion
}

