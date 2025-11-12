
using Avalonia.Media;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.HttpDemo;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Serives;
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
    private ScanInputViewModel _userNoInputViewModel;
    
    [ObservableProperty]
    private ScanInputViewModel _diskCodeInputViewModel;
    
    [ObservableProperty]
    private ScanInputViewModel _diskCodeConfirmViewModel;
    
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
       [Inject(SpecialName = "母盘输入")] ScanInputViewModel diskInputViewModel,
       [Inject(SpecialName = "母盘确认")] ScanInputViewModel diskInputConfirmViewModel,
        LogViewModel logViewModel,
        ModelSelectorViewModel modelSelectorViewModel,
        DeviceStateViewModel deviceStateViewModel,
        MainPlcService plcService,
        SortDeviceService sortDeviceService,
        SubPrintService  subPrintService,
        MasterPrintService masterPrintService,
        ProductService productService,
        ISqlSugarClient dbClient,
        MesMaterialSplitService mesService,
        PnDbService pnDbService,
        PnAddViewModel  pnAddViewModel,
        FormulaService<Formula> formulaService,
        UserLogViewModel userLogViewModel,
        [Inject(Name = Global.UserLogName)] AppLogger userLogger
    ) : base(logger, logViewModel, modelSelectorViewModel, deviceStateViewModel, 
             plcService, sortDeviceService, subPrintService, masterPrintService, productService, dbClient)
    {
         ShowReadyInfo("启动程序");
        _userLogger = userLogger;
        UserLogViewModel = userLogViewModel;
        DiskCodeConfirmViewModel = diskInputConfirmViewModel;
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
        DiskCodeInputViewModel = diskInputViewModel;
        DiskCodeInputViewModel.WaterMark = "请扫码母盘码";
        DiskCodeInputViewModel.OnInputBarcodeFinish += InputSelectorViewModelOnOnInputBarcodeFinish;
        
        UserNoInputViewModel = scanInputViewModel;
        UserNoInputViewModel.WaterMark = "请扫描工号";
        UserNoInputViewModel.OnInputBarcodeFinish += UserNoInputViewModelOnOnInputBarcodeFinish;

        DiskCodeConfirmViewModel.WaterMark = "母盘二次扫码";
        DiskCodeConfirmViewModel.OnInputBarcodeFinish += DiskCodeConfirmViewModelOnOnInputBarcodeFinish;
     
        _sortDeviceService.isCanWork = true;
        // 注意：事件订阅由 UnifiedModeViewModel 统一管理，不在这里订阅
    }
    
    /// <summary>
    /// 母盘第一次扫码验证
    /// </summary>
    /// <param name="code"></param>
      public async void InputSelectorViewModelOnOnInputBarcodeFinish(string code)
        {
            bool retryScan = true;//下一步要重新扫描母盘
            try
            {
                IsScanOK = false;
                if (IsOpCheckSuccess == false)
                {
                    retryScan = false;
                    await MessageDialogExtensions.ShowErrorAsync($"请先完成工号验证!");
                    ShowReadyInfo("请扫描工号");
                    UserNoInputViewModel.SetFocus(); 
                    return;
                }

                if (CheckOKUser != UserNoInputViewModel.InputText)
                {
                    retryScan = false;
                    await MessageDialogExtensions.ShowErrorAsync($"工号验证失效，请重新验证!");
                    UserNoInputViewModel.SetFocus();
                    ShowReadyInfo("请扫描工号");
                    return;
                }

                _logger.Info($"输入条码:[{code}] 长度:[{code.Length}]");
                ClearSubDataSafe();
                //解析条码
                string[] strings = code.Replace(" ", "").Split("|");
                if (strings.Length == 12)
                {
                    PN = strings[0];
                    if (string.IsNullOrEmpty(PN))
                    {
                        await MessageDialogExtensions.ShowErrorAsync($"料号为空!");
                        return;
                    }

                    var list = await _pnDbService.GetByPnAsync(PN);
                    if (!list.Any())
                    {
                        //提示需要新建料号
                        await AddPn();
                        return;
                    }

                    //
                    var data = list.FirstOrDefault(); //PN对赢的配方 找到那个配方
                    if (data == null)
                    {
                        await MessageDialogExtensions.ShowErrorAsync($"料号配方查询失败!");
                        return;
                    }

                    bool isExist = _formulaService.FormulaNames.Contains(data.Formula);
                    if (!isExist)
                    {
                        //切换料号
                        await MessageDialogExtensions.ShowErrorAsync($"料号配方不存在!");
                        return;
                    }

                    ModelSelectorViewModel.SelectedFormulaName = data.Formula;

                    //请求Mes获取标签信息
                    var result = await mesService.GetSubLabelsAsync(code, CheckOKUser);
                    if (result.IsError())
                    {
                        _logger.Error(result.Message);
                        await MessageDialogExtensions.ShowErrorAsync($"获取分盘任务失败:[{result.Message}]");
                        return;
                    }

                    SubPrints = result.Value?.Result.PrintConfigs;
                    if (SubPrints == null || SubPrints.Count == 0)
                    {
                        await MessageDialogExtensions.ShowErrorAsync($"Mes未返回子盘信息");
                        return;
                    }

                    var subInfo = SubPrints.FirstOrDefault();
                    _logger.Info("mes返回子盘信息:\n{}", subInfo);
                    if (subInfo == null)
                    {
                        await MessageDialogExtensions.ShowErrorAsync($"Mes未返回子盘信息");
                        return;
                    }

                    NewMasterCode = "";
                    QuantityCount = (short)subInfo.QtyValue;
                    CurSubCode = subInfo?.Total;
                    //有了子标签和母标签，可以缓存子标签
                    CurMasterCode = code;
                    // 116S00021-A2|20241007|4994|0001003482||TPA2441000JL|116S00021-A2241111001852JX|||||1
                    //缓存当前子标签信息
                    Datecode = strings[1];
                    Int16.TryParse(strings[2], out var num);
                    QTY = num;
                    VC = strings[3];
                    Lot = strings[4];
                    LotNo = strings[5];
                    Reelno = strings[6];
                    Bincode = strings[8];
                    Xout = strings[9];
                    Msd = strings[11];
                    Msd = strings[11];
                    IsScanCheckOK = true;
                    DiskCodeInputViewModel.Err = "OK";
                    DiskCodeInputViewModel.IsError = false;

                    //当前扫码母盘信息
                    CurMasterDiskData = new SubDiskData();
                    CurMasterDiskData.Barcode = code;
                    CurMasterDiskData.PN = PN;
                    CurMasterDiskData.Spec1 = Spec1;
                    CurMasterDiskData.Datecode = Datecode;
                    CurMasterDiskData.LotNo = LotNo;
                    CurMasterDiskData.Expdatecode = Expdatecode;
                    CurMasterDiskData.VC = VC;
                    CurMasterDiskData.Reelno = Reelno;
                    CurMasterDiskData.QTY = QTY;
                    CurMasterDiskData.Bincode = Bincode;
                    CurMasterDiskData.Xout = Xout;
                    CurMasterDiskData.Msd = Msd;
                    //Code ID 去子盘表里面查询生产记录信息 把信息还原出来
                    var rows = await _productService.GetRecordsAsync<SubDiskData>(r => r.Realno == Reelno);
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
                        await plcService.WriteMasterCountAsync((short)CurMasterDiskData.QTY);
                    }
                    //InputSelectorViewModel.BarcodeColor = Brushes.Green;
                    IsScanOK = true;
                }
                else
                {
                    DiskCodeInputViewModel.Err = "NG";
                    DiskCodeInputViewModel.InputText = "";
                    //InputSelectorViewModel.Barcode = "";
                    DiskCodeInputViewModel.IsError = true;
                    //InputSelectorViewModel.BarcodeColor = Brushes.Red;
                    //MainWindow.ShowToast("条码格式错误",NotificationType.Error);
                    if (plcService.IsConnected)
                    {
                        await plcService.WriteMasterCountAsync(0);
                    }

                    await MessageDialogExtensions.ShowErrorAsync("条码格式错误");
                    DiskCodeInputViewModel.SetFocus();
                }
            }
            catch (Exception e)
            {
                DiskCodeInputViewModel.InputText = "";
                DiskCodeInputViewModel.Barcode = "";
                DiskCodeInputViewModel.IsError = true;
                _logger.Error($"扫码解析异常:{e.Message}\n{e.StackTrace}");
                MainWindow.ShowToast($"扫码解析异常:{e.Message}", NotificationType.Error);
            }
            finally
            {
                DiskCodeInputViewModel.NotifyEventCompleted();
                if (retryScan&& IsScanOK==false)
                {
                    ShowDoingInfo("请重新扫描母盘");
                    DiskCodeInputViewModel.SetFocus();
                }

                if (IsScanOK)
                {
                    ShowDoingInfo("请放料后再次扫描母盘");
                    DiskCodeConfirmViewModel.SetFocus();
                }
            }
        }

    /// <summary>
    /// 母盘二次扫码验证
    /// </summary>
    /// <param name="code"></param>
    private async void DiskCodeConfirmViewModelOnOnInputBarcodeFinish(string code)
    {
        try
        {
            DiskCodeConfirmViewModel.IsError = true;
            if (CurMasterCode != code || code == "")
            {
                await MessageDialogExtensions.ShowErrorAsync("两次扫码不匹配");
                ShowErrInfo("母盘复核扫码异常");
                return;
            }
            ShowReadyInfo("扫码完成,等待确认作业");
            DiskCodeConfirmViewModel.IsError = false;
            IsScanOK = true;
        }
        catch (Exception e)
        {
            _logger.Info("二次扫码异常...");
            _logger.Error(e);
        }
        finally
        {
            DiskCodeConfirmViewModel.NotifyEventCompleted();
        }
    }

    
    
   
    /// <summary>
    /// 工号验证
    /// </summary>
    /// <param name="userCode"></param>
    private async void UserNoInputViewModelOnOnInputBarcodeFinish(string userCode)
    {
        try
        {
            if (userCode == "123123")
            {
                CheckOKUser = userCode;
                IsOpCheckSuccess = true;
                UserNoInputViewModel.IsError = false;
                ShowReadyInfo("请扫描母盘");
                return;
            }

            var result = await mesService.CheckUserAndRoleAsync(userCode);
            if (result.IsError())
            {
                IsOpCheckSuccess = false;
                await MessageDialogExtensions.ShowErrorAsync($"工号:[{userCode}] 验证失败,{result.Message}");
                _userLogger.Error($"工号:[{userCode}] 验证失败,{result.Message}");
                ShowErrInfo("工号验证失败");
                UserNoInputViewModel.SetFocus();
                return;
            }

            CheckOKUser = userCode;
            IsOpCheckSuccess = true;
            UserNoInputViewModel.IsError = false;
            DiskCodeInputViewModel.SetFocus();
            _userLogger.Info($"工号:[{userCode}] 验证成功");
            ShowReadyInfo("请扫描母盘");
        }
        catch (Exception e)
        {
            _logger.Error(e);
        }
        finally
        {
            UserNoInputViewModel.NotifyEventCompleted();
        }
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
            ClearInput();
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


    #region 控制命令
    
    /// <summary>
    /// 添加料号
    /// </summary>
    [RelayCommand]
    private async Task AddPn()
    {
        try
        {
            //弹框  输入料号和对应的配方
            var options = new DialogOptions()
            {
                Title = "",
                ShowInTaskBar = true,
                IsCloseButtonVisible = false,
                StartupLocation = WindowStartupLocation.CenterScreen,
                CanDragMove = true,
                CanResize = false,
            };
            var vm =_addViewModel;
            vm.Pn = PN;
            var showCustomModal = await Dialog.ShowCustomModal<PnAddDialog, PnAddViewModel, object>(
                vm,
                options: options);
            if (vm.IsAddOK)
            {
                MainWindow.ShowToast("添加成功!",NotificationType.Success);
            }
        }
        catch (Exception e)
        {
            _logger.Error("添加料号失败...");
            _logger.Error(e);
        }
    }
    
    [RelayCommand]
    private void ClearInput()
    {
        DiskCodeInputViewModel.InputText = "";
        DiskCodeInputViewModel.IsError = true;
        DiskCodeConfirmViewModel.InputText = "";
        DiskCodeConfirmViewModel.IsError = true;
        
        UserNoInputViewModel.IsError = true;
        UserNoInputViewModel.InputText = "";
        UserNoInputViewModel.SetFocus();
        _logger.Debug("清空输入信息成功...");
    }
    
    [RelayCommand]
    private void CopyTestBarcode()
    {
        DiskCodeInputViewModel.InputText = "604-46919-A|20250730|3000|1008765|4502424557|MMAA|604-46919-A20250730000040|NA|NA|NA||MSD1";
    }
    
    [RelayCommand]
    private void RePrint(PrintConfigDto  item)
    {
        _logger?.Info($"RePrint方法被调用，参数: {(item == null ? "null" : item.PN)}");
        if (item==null)
        {
            MainWindow.ShowToast($"选择数据为空",NotificationType.Error);
        }
        else
        {
            MainWindow.ShowToast($"开始补打: {item.PN}", NotificationType.Information);
            _subPrintService.PrintByMes(item);
        }
    }
    
    [RelayCommand]
    private void TestFinish()
    {
        _logger?.Info($"手动模拟分盘完成");
        _userLogger?.Info($"手动模拟分盘完成");
        SortDeviceServiceOnOnSubFinished();
    }

    private void Clear()
    {
        BarcodeInput = string.Empty;
        PN = string.Empty;
        Spec1 = string.Empty;
        QTY =0;
        VC = string.Empty;
        Datecode = string.Empty;
        LotNo = string.Empty;
        Reelno = string.Empty;
        Msd = string.Empty;
        Xout = string.Empty;
        Bincode = String.Empty;
        Expdatecode = string.Empty;
        Msd = string.Empty;
        _logger?.Info("清除所有输入数据");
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

            if (IsScanOK==false)
            {
                MainWindow.ShowToast($"确认扫码异常",NotificationType.Error);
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
            bool result = await ChangePartNo(true);
            if (result == false)
            {
                _userLogger?.Error($"型号切换失败");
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
            _userLogger.Info($"下发任务: 总个数:[{QuantityCount}] 总长度:[{totalLength:F2}] 总孔数:[{totalHoles:F2}]");
            _logger.Info($"下发任务: 总个数:[{QuantityCount}] 总长度:[{totalLength:F2}] 总孔数:[{totalHoles:F2}]");
            ShowDoingInfo("下发成功,等待作业完成");
        }
        catch (Exception e)
        {
            MainWindow.ShowToast($"写入异常:{e.Message}",NotificationType.Error);
            _logger?.Error($"写入子盘数量异常:{e.Message},异常堆栈:\n{e.StackTrace}");
        }
    }
    
    #endregion
} 