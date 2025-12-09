
using Avalonia.Media;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.HttpDemo;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Curves.logger;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.UserCtrl;
using INET.Tools;
using SqlSugar;
using Ursa.Controls;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// MES模式 ViewModel
/// </summary>
public partial class MesModeViewModel : BaseModeViewModel
{
    #region MES模式特有的界面数据绑定
    
    public enum InfoType
    {
        Ready,//就绪状态
        Doing,//工作中
        Err,//错误
    }
    
    [ObservableProperty]
    private InfoType currentInfoType = InfoType.Ready;


    [NotifyPropertyChangedFor(nameof(DisplayInfoBrush))]
    [ObservableProperty]
    private string _displayInfo = "";
    
    public void ShowWorkInfo(string info,InfoType infoType)
    {
        CurrentInfoType = infoType;
        DisplayInfo = info;
    }
    public void ShowReadyInfo(string info)
    {
        CurrentInfoType = InfoType.Ready;
        DisplayInfo = info;
    }

    public void ShowDoingInfo(string info)
    {
        CurrentInfoType = InfoType.Doing;
        DisplayInfo = info;
    }
    
    public void ShowErrInfo(string info)
    {
        CurrentInfoType = InfoType.Err;
        DisplayInfo = info;
    }
    
    
    public IBrush DisplayInfoBrush =>
        CurrentInfoType switch
        {
            InfoType.Ready => new SolidColorBrush(Colors.Green),
            InfoType.Doing => new SolidColorBrush(Colors.Orange),
            InfoType.Err => new SolidColorBrush(Colors.Red),
            _ => new SolidColorBrush(Colors.Gray)
        };
    
    
    private PnAddViewModel _addViewModel;
    
    [ObservableProperty]
    private UserLogViewModel _userLogViewModel;

    [ObservableProperty]
    private bool _isOpCheckSuccess = false;

    
    public string CheckOKUser { get; set; } // 缓存当前检查OK的用户名
    
    /// <summary>
    /// 当前扫码的母标签
    /// </summary>
    public string CurMasterCode { get; set; }
    
    /// <summary>
    /// 新母盘标签
    /// </summary>
    public string NewMasterCode { get; set; }
    
    // 子标签
    public string? CurSubCode { get; set; }
    
    /// <summary>
    /// 子盘信息
    /// </summary>
    public List<PrintConfigDto> SubPrints { get; set; }
    
    /// <summary>
    /// 新母盘信息
    /// </summary>
    public List<PrintConfigDto> NewMasterPrints { get; set; }
    
    public bool IsScanOK { get; set; }
    
    #endregion
    
    #region MES模式特有的服务注入
    
    private readonly MesMaterialSplitService mesService;
    private readonly PnDbService _pnDbService;
    private readonly FormulaService<Formula> _formulaService;
    
    private readonly AppLogger _userLogger;
    
    #endregion
    public MesModeViewModel()
    {
    }
    
    public MesModeViewModel(
       [Inject(Name = "主界面")] AppLogger logger,
       [Inject(SpecialName = "工号输入")] ScanInputViewModel scanInputViewModel,
        LogViewModel logViewModel,
        ModelSelectorViewModel modelSelectorViewModel,
        DeviceStateViewModel deviceStateViewModel,
        MainPlcService plcService,
        SortDeviceService sortDeviceService,
      
        ProductService productService,
        ISqlSugarClient dbClient,
        MesMaterialSplitService mesService,
        PnDbService pnDbService,
        PnAddViewModel  pnAddViewModel,
        FormulaService<Formula> formulaService,
        UserLogViewModel userLogViewModel,
        [Inject(Name = Global.UserLogName)] AppLogger userLogger
    ) : base(logger, logViewModel, modelSelectorViewModel, deviceStateViewModel, 
             plcService, sortDeviceService, productService, dbClient)
    {
         ShowReadyInfo("启动程序");
        _userLogger = userLogger;
        UserLogViewModel = userLogViewModel; 
        _formulaService = formulaService;
        _addViewModel = pnAddViewModel;
        _pnDbService = pnDbService;
        this.mesService = mesService;

        #region 设置Mes模式相关设置
        IsQtyEnable = false;
        IsShowMasterPrint = false;
        IsMesMode = true;
        #endregion
        
        _userLogger.Debug("启动程序");
     
        _sortDeviceService.isCanWork = true;
        // 注意：事件订阅由 UnifiedModeViewModel 统一管理，不在这里订阅
    }

    #region 重写基类方法 - MES模式特有逻辑
    
    /// <summary>
    /// 重写子盘作业完成处理，添加MES特有的逻辑（先获取MES数据，再处理）
    /// </summary>
    protected override async void SortDeviceServiceOnOnSubFinished()
    {
        try
        {
            if (IsMesMode == false)
            {
                return;
            }
            ShowReadyInfo("分盘完成，开始打印标签");
            _logger.Info($"收到子盘作业完成（MES模式）");
            _userLogger.Info($"收到子盘作业完成（MES模式）");
            // 根据子标签打印获取新母盘标签
            var newMasterResult = await mesService.GetMasterLabelAsync(CurMasterCode, CheckOKUser, CurSubCode);
            if (newMasterResult.IsError())
            {
                _userLogger.Error("获取新母盘标签异常:" + newMasterResult.Message);
                _logger.Error("获取新母盘标签异常:" + newMasterResult.Message);
                ShowErrInfo("获取新母盘标签异常");
                return;
            }

            NewMasterPrints = newMasterResult.Value?.Result.PrintConfigs;
            if (NewMasterPrints == null || NewMasterPrints.Count == 0)
            {
                NewMasterCode = "";
                _userLogger.Error("获取新母盘标签为空");
                _logger.Error("获取新母盘标签为空");
                ShowErrInfo("获取新母盘标签异常");
                return;
            }

            var subInfo = SubPrints.FirstOrDefault();
            _logger.Info("mes子盘信息:\n{}", subInfo);

            if (subInfo == null)
            {
                ShowErrInfo("Mes未返回子盘信息");
                _userLogger.Error("Mes未返回子盘信息");
                await MessageDialogExtensions.ShowErrorAsync($"Mes未返回子盘信息");
                return;
            }

            var masterInfo = NewMasterPrints.FirstOrDefault();
            _logger.Info("mes返回新母盘信息:\n{}", subInfo);
            if (masterInfo == null)
            {
                ShowErrInfo("Mes未返回新母盘信息");
                _userLogger.Error("Mes未返回新母盘信息");
                await MessageDialogExtensions.ShowErrorAsync($"Mes未返回新母盘信息");
                return;
            }

            //MasterPrint();
            var mesValue = subInfo?.QtyValue ?? 0;

            // 读取完成数量，计算
            short count = (short)Math.Round(plcService.Data.CurFinishCount);
            if (mesValue != count)
            {
                _logger.Error($"Mes需求:[{mesValue}] !=实际完成:[{count}]!");
                _userLogger.Warn($"Mes需求:[{mesValue}] !=实际完成:[{count}]!");
            }

            // 处理子盘数据（公共逻辑）
            SubDiskData subDiskData = ParseSubDiskData(subInfo);
            SubDiskData newDiskData = ParseSubDiskData(masterInfo);
            DateTime dt = DateTime.Now;
            subDiskData.FinishDate = dt;
            subDiskData.Type = "子盘";
            newDiskData.Type = "新母盘";
            newDiskData.FinishDate = dt;
            subDiskData.UseDateStr = dt.ToString("yyyyMMdd");
            newDiskData.UseDateStr = dt.ToString("yyyyMMdd");

            short leftQty = (short)(CurMasterDiskData.QTY - subDiskData.QTY);

            QTY = leftQty;
            CurMasterDiskData.Type = "旧母盘";

            CurMasterDiskData.FinishDate = dt;
            CurMasterDiskData.UseDateStr = dt.ToString("yyyyMMdd");
            //生成一个作业流水号

            //CurMasterDiskData.QTY = leftQty;
            //ProcessSubDiskData(subDiskData);

            // 调用自定义处理（打印和保存）
            await PrintAndSave(subInfo, masterInfo);

            var workRecord = GenerateWorkRecord(masterInfo: CurMasterDiskData, subInfo: subDiskData,
                newInfo: newDiskData, dt);
            await Task.Run(async () =>
            {
                await _productService.SaveRecordAsync(workRecord);

                await _productService.SaveRecordAsync(CurMasterDiskData);
                await _productService.SaveRecordAsync(subDiskData);
                await _productService.SaveRecordAsync(newDiskData);
            });
            ShowReadyInfo("子盘分盘打印完成");
            // MES模式特有：上报完成数据给Mes
            //TODO 先屏蔽完成
            /*var upResult = await mesService.CompleteJobAsync(CurMasterCode, CheckOKUser, CurSubCode, NewMasterCode);
            if (upResult.IsError())
            {
                _logger.Error($"作业完成结果上传Mes异常:{upResult.Message}");
            }*/
        }
        catch (Exception e)
        {
            _logger.Error($"MES模式子盘完成处理异常:{e.Message},\n异常堆栈:{e.StackTrace}");
            _userLogger.Error($"MES模式子盘完成处理异常:{e.Message}");
        }
        finally
        {
            //清空输入
        }
    }


    private DiskWorkRecord GenerateWorkRecord(SubDiskData masterInfo, SubDiskData subInfo,SubDiskData newInfo,DateTime dt)
    {
        var workRecord = new DiskWorkRecord();
        workRecord.FinishDate = dt;
        workRecord.UseDateStr = dt.ToString("yyyyMMdd");
        workRecord.FormulaName =CurFormula.Name;
        workRecord.Lot=masterInfo.Lot;
        workRecord.LotNo = masterInfo.LotNo;
        workRecord.MasterBarcode = masterInfo.Barcode;
        workRecord.SubBarcode=subInfo.Barcode;
        workRecord.NewMasterBarcode=newInfo.Barcode;
        workRecord.Pn = masterInfo.PN;
        workRecord.TotalCount = masterInfo.QTY;
        workRecord.UseCount= subInfo.QTY;
        workRecord.LeftCount=newInfo.QTY;
        workRecord.OpUser = CheckOKUser;
        return workRecord;
    }
    
    #endregion
    
} 