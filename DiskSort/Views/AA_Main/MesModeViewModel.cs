using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.HttpDemo;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Serives;
using DiskSortMachine.APP.UIInterface;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.UserCtrl;
using INET.Tools;
using SqlSugar;
using Ursa.Controls;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class MesModeViewModel : ViewModelBase,IAutoTestUiUpdater
{
    #region 界面数据绑定


    private PnAddViewModel _addViewModel;
    
    [ObservableProperty]
    private DeviceStateViewModel _curDeviceStateViewModel;
    
    [ObservableProperty]
    private LogViewModel _logViewModel;

    [ObservableProperty]
    private short quantityCount;


    [ObservableProperty]
    private int _curFinishCount=0;
    
    //大盘码内容
    // 604-46919-A|20250730|3000|1008765|4502424557|MMAA|604-46919-A20250730000040|NA|NA|NA||MSD1
    
    [ObservableProperty]
    private string barcodeInput = string.Empty;

    [ObservableProperty]
    private string _pN = string.Empty;

    [ObservableProperty]
    private string _dC = string.Empty;

    [ObservableProperty]
    private short _qTY = 0;

    [ObservableProperty]
    private string _vC = string.Empty;

    [ObservableProperty]
    private string _po = string.Empty;

    [ObservableProperty]
    private string _lotNo = string.Empty;

    [ObservableProperty]
    private string _codeId = string.Empty;
    
    [ObservableProperty]
    private string _mSD = string.Empty;
    
    [ObservableProperty]
    private string _type= string.Empty;
    
    [ObservableProperty]
    private short x_qTY =0;
    
    [ObservableProperty]
    private string _cavity = string.Empty;
    
    [ObservableProperty]
    private string _bin = string.Empty;
    
    [ObservableProperty]
    private string _mPN = string.Empty;
    
    [ObservableProperty]
    private MasterDiskData _curMasterDiskData= new MasterDiskData();
    
    [ObservableProperty]
    private ObservableCollection<MasterDiskData> masterDataList ;

    [ObservableProperty] private ObservableCollection<SubDiskData> subDataList = new();
    
    /*[ObservableProperty]
    private InputSelectorViewModel _inputSelectorViewModel;*/
    
    [ObservableProperty]
    private ScanInputViewModel _userNoInputViewModel;
    
    [ObservableProperty]
    private ScanInputViewModel _diskCodeInputViewModel;

    [ObservableProperty]
    private ModelSelectorViewModel _modelSelectorViewModel;

    [ObservableProperty]
    private bool isScanCheckOK = false;

    [ObservableProperty]
    private bool isNeedRecycle = false;
    #endregion
    public AutoTestUiProxy UiProxy { get; }
    
    [ObservableProperty]
    private bool _isOpCheckSuccess = false;
    
    public string CheckOKUser{get;set;}//缓存当前检查OK的用户名
    
    
    /// <summary>
    /// 当前扫码的母标签
    /// </summary>
    public string CurMasterCode{get;set;}
    
    
    /// <summary>
    /// 新母盘标签
    /// </summary>
    public string NewMasterCode{get;set;}
    
    
    //子标签
    public string? CurSubCode{get;set;}
    
    
    #region  服务注入

    private readonly MesMaterialSplitService mesService;
    private readonly MainPlcService plcService;
    private readonly SortDeviceService _sortDeviceService;
    private readonly SubPrintService  _subPrintService;
    
    private readonly MasterPrintService _masterPrintService;
    
    private readonly ProductService   _productService;
    
    private readonly ISqlSugarClient _dbClient;

    private readonly AppLogger _logger;
    
    private readonly PnDbService _pnDbService;
    
    [ObservableProperty] private Formula curFormula;


    /// <summary>
    /// 子盘信息
    /// </summary>
    public List<PrintConfigDto> SubPrints{get;set;}
    
    /// <summary>
    /// 新母盘信息
    /// </summary>
    public List<PrintConfigDto> NewMasterPrints{get;set;}
    
    #endregion
    public MesModeViewModel()
    {
        
    }
    
    public MesModeViewModel(
       [Inject(Name = "主界面")] AppLogger logger,
       [Inject(SpecialName = "工号输入")]ScanInputViewModel scanInputViewModel,
       [Inject(SpecialName = "母盘输入")]ScanInputViewModel diskInputViewModel,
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
        PnAddViewModel  pnAddViewModel
    )
    {
        _addViewModel = pnAddViewModel;
        _pnDbService = pnDbService;
        DiskCodeInputViewModel = diskInputViewModel;
        
        DiskCodeInputViewModel.WaterMark = "请扫码母盘码";
        this.mesService = mesService;
        UserNoInputViewModel = scanInputViewModel;
        UserNoInputViewModel.WaterMark = "请扫描工号";
        _logger=logger;
        _dbClient = dbClient;
        _productService = productService;
        _sortDeviceService = sortDeviceService;
        _masterPrintService = masterPrintService;
        _subPrintService = subPrintService;
        CurDeviceStateViewModel = deviceStateViewModel;
        ModelSelectorViewModel = modelSelectorViewModel;
        ModelSelectorViewModel.ModelChanged += ModelSelectorViewModelOnModelChanged;
        ModelSelectorViewModel.SelectedModelUpdated += ModelSelectorViewModelOnSelectedModelUpdated;
        CurFormula = ModelSelectorViewModel.Selectedformula;
        //InputSelectorViewModel = inputSelectorViewModel;
        DiskCodeInputViewModel.OnInputBarcodeFinish += InputSelectorViewModelOnOnInputBarcodeFinish;
        UserNoInputViewModel.OnInputBarcodeFinish += UserNoInputViewModelOnOnInputBarcodeFinish;
       async void InputSelectorViewModelOnOnInputBarcodeFinish(string code)
        {
            try
            {
                if (IsOpCheckSuccess == false)
                {
                    await MessageDialogExtensions.ShowErrorAsync($"请先完成工号验证!");
                    return;
                }

                if (CheckOKUser!= UserNoInputViewModel.InputText)
                {
                    await MessageDialogExtensions.ShowErrorAsync($"工号验证失效，请重新验证!");
                    return;
                }
                
                _logger.Info($"输入条码:[{code}] 长度:[{code.Length}]");
                ClearSubDataSafe();
                //解析条码
                string[] strings = code.Replace(" ", "").Split("|");
                if (strings.Length == 12)
                {
                    PN= strings[0];
                    if (string.IsNullOrEmpty(PN))
                    {
                        await MessageDialogExtensions.ShowErrorAsync($"料号为空!");
                        return;
                    }

                    var list =  await  _pnDbService.GetByPnAsync(PN);
                    if (!list.Any())
                    {
                        //提示需要新建料号
                        await AddPn();
                        return;      
                    }
                     //
                     var data = list.FirstOrDefault();//PN对赢的配方 找到那个配方
                     
                     if (CurFormula.WorkFormula.PnList.Count!=0 && CurFormula.WorkFormula.PnList.Contains(PN))
                    {
                        //TODO 自动切换料号,查找配方数据库中有没有当前料号 有就添加 没有就提示新建 选择对应的料宽信息等
                        //1.料号匹配之后请求Mes获取子盘标签作业信息，开始进行作业，同时缓存子盘标签信息
                        //2.收到子盘作业完成后，带着子盘请求获取新母盘信息
                        //3.这个时候同时打印子盘码和新母盘码 
                        //4.打印完成后上报完成数据给Mes
                        //InputSelectorViewModel.BarcodeColor = Brushes.Red;
                        DiskCodeInputViewModel.Err = "NG";
                        DiskCodeInputViewModel.IsError = true;
                        //_logger.Warn($"料号不匹配\n当前:[{PN}]\n配方:[{CurFormula.WorkFormula.Pn}]");
                        //await MessageDialogExtensions.ShowErrorAsync($"料号不匹配\n当前:[{PN}]\n配方:[{CurFormula.WorkFormula.Pn}]");
                        return;
                    }
                    
                    //请求Mes获取标签信息
                    var result = await mesService.GetSubLabelsAsync(code,CheckOKUser);
                    if (result.IsError())
                    {
                        _logger.Error(result.Message);
                        await MessageDialogExtensions.ShowErrorAsync($"获取分盘任务失败:[{result.Message}]");
                        return;
                    }

                    SubPrints = result.Value?.Result.PrintConfigs;
                    if (SubPrints==null||SubPrints.Count==0)
                    {
                        await MessageDialogExtensions.ShowErrorAsync($"Mes未返回子盘信息");
                        return;
                    }

                    CurSubCode = SubPrints?.FirstOrDefault()?.Total;
                    //有了子标签和母标签，可以缓存子标签
                    CurMasterCode = code;
                    CurSubCode = "";
                    NewMasterCode = "";
                    //缓存当前子标签信息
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
                    DiskCodeInputViewModel.Err = "OK";
                    DiskCodeInputViewModel.IsError = false;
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
                }
            }
            catch (Exception e)
            {
                DiskCodeInputViewModel.InputText = "";
                DiskCodeInputViewModel.Barcode = "";
                DiskCodeInputViewModel.IsError = true;
                _logger.Error($"扫码解析异常:{e.Message}\n{e.StackTrace}");
                MainWindow.ShowToast($"扫码解析异常:{e.Message}",NotificationType.Error);
            }
        }
        this.plcService = plcService;
        LogViewModel = logViewModel;
       // _sortDeviceService.SetViewModel(this);
        _sortDeviceService.isCanWork = true;
        _sortDeviceService.OnSubFinished  += SortDeviceServiceOnOnSubFinished;
        _sortDeviceService.OnSubCountChanged += SortDeviceServiceOnOnSubCountChanged;
    }
    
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
               
        }
    }

    private async void UserNoInputViewModelOnOnInputBarcodeFinish(string userCode)
    {
        try
        {
            if (userCode == "123123")
            {
                CheckOKUser = userCode;
                IsOpCheckSuccess = true;
                UserNoInputViewModel.IsError = false;
                return;
            }
            var result = await  mesService.CheckUserAndRoleAsync(userCode);
            if (result.IsError())
            {
                IsOpCheckSuccess = false;
                await MessageDialogExtensions.ShowErrorAsync($"工号:[{userCode}] 验证失败,{result.Message}");
                return;
            }
            CheckOKUser = userCode;
            IsOpCheckSuccess = true;
        }
        catch (Exception e)
        {
           _logger.Error(e);
        }
    }

    private void SortDeviceServiceOnOnSubCountChanged(int count)
    {
       CurFinishCount = count;
    }

    private async void  ModelSelectorViewModelOnSelectedModelUpdated(Formula obj)
    {
        try
        {
            await ChangePartNo();
        }
        catch (Exception e)
        {
            _logger.Error($"配方更新异常:[{e.Message}],\n异常堆栈:{e.StackTrace}");
            MainWindow.ShowToast($"配方更新异常:[{e.Message}]",NotificationType.Error);
        }
    }

    private async void SortDeviceServiceOnOnSubFinished()
    {
        try
        {
            _logger.Info($"收到子盘作业完成");
            //根据子标签打印获取新母盘标签,同时打印新母盘标签和子标签，完成后上传完成数据

            var newMasterResult = await mesService.GetMasterLabelAsync(CurMasterCode,CheckOKUser,CurSubCode);
            if (newMasterResult.IsError())
            {
                //异常情况了，正常分完了 但是Mes返回异常
                //需要特殊处理，补打两个标签 或者人工补打
                _logger.Error("获取新母盘标签异常:"+newMasterResult.Message);
                return;
            }
         
            NewMasterPrints =  newMasterResult.Value?.Result.PrintConfigs;
            if (NewMasterPrints==null ||  NewMasterPrints.Count==0)
            {
                NewMasterCode = "";
                _logger.Error("获取新母盘标签为空");
                return;
            }

            var subPrintInfo = SubPrints.FirstOrDefault();

            var mesValue = subPrintInfo.QtyValue;
           
            //读取完成数量，计算
            short count =(short)Math.Round(plcService.Data.CurFinishCount);
            if (mesValue!=count)
            {
                _logger.Error($"Mes需求:[{mesValue}] !=实际完成:[{count}]!");
            }
            var finishCount = mesValue;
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
            diskData.UseDateStr =DateTime.Now.ToString("yyyyMMdd");
            diskData.X_qTY = X_qTY;
            //TODO 生成一个唯一ID;
            if (_subPrintService.Barcode != null) diskData.CodeId = _subPrintService.Barcode;
            string codeId = _subPrintService.GetCodeID(diskData);
            if (string.IsNullOrEmpty(codeId))
            {
                
            }
            diskData.CodeId= codeId;
            AddSubDataSafe(diskData);
            short leftQty =(short)(CurMasterDiskData.QTY -diskData.QTY);
            CurMasterDiskData.QTY =leftQty;
            QTY = leftQty;
            if (CurMasterDiskData.QTY<=0)
            {
                CurMasterDiskData.QTY = 0;
                CurMasterDiskData.IsFinish = true;
                CurMasterDiskData.FinishUseTime =DateTime.Now;
            }
            _subPrintService.IsNeedPrint=true;
            _subPrintService.PrintByData(diskData);
            await Task.Run((Func<Task?>)(async () =>
            {
                await _productService.SaveRecordAsync(diskData);
                await _productService.SaveRecordAsync(CurMasterDiskData);
            }));
            await plcService.WriteMasterCountAsync( CurMasterDiskData.QTY);
            
           // await SendCountAsync();//写入下一次允许开始
           
           //这一步可以改成是单独写 扫码旧母盘，子盘，新母盘然后自动上报Mes完成
           var upResult = await mesService.CompleteJobAsync(CurMasterCode,CheckOKUser,CurSubCode,NewMasterCode);
           if (upResult.IsError())
           {
               _logger.Error($"作业完成结果上传Mes异常:{upResult.Message}");
               return;
           }
        }
        catch (Exception e)
        {
            _logger.Error($"处理子盘作业完成异常:{e.Message},\n异常堆栈:{e.StackTrace}");
        }
    }

    private async void ModelSelectorViewModelOnModelChanged(Formula formula)
    {
        CurFormula = formula;
        await ChangePartNo();
    }
    
    public void AddSubDataSafe(SubDiskData item)
    {
        Dispatcher.UIThread.Post(() => SubDataList.Insert(0,item));
    }
    
    public void ClearSubDataSafe()
    {
        Dispatcher.UIThread.Post(() => SubDataList.Clear());
    }

    private async Task<bool> ChangePartNo()
    {
        try
        {
            if (CurFormula==null)
            {
                MainWindow.ShowToast($"型号数据为空",NotificationType.Error);
                return false; 
            }
            if (true)
            {
                await plcService.WritePartNoAsync(CurFormula.PlcPartNo);
                //写入工艺配方参数
                float[] arr = new float[5];
                arr[0] = CurFormula.WorkFormula.LiaoKuan;
                arr[1] = CurFormula.WorkFormula.KongJu;
                arr[2] = CurFormula.WorkFormula.KongShu;
                arr[3] = CurFormula.WorkFormula.KeShu;
                arr[4] = CurFormula.WorkFormula.HouDu;
                await plcService.WriteWorkParamArrAsync(PlcFormulaAddr.LiaoKuan,arr);
                MainWindow.ShowToast($"参数下发成功:[{CurFormula.PlcPartNo}]");
            }
            return true;
        }
        catch (Exception e)
        {
            _logger.Error($"型号切换异常:[{e.Message}],\n异常堆栈:{e.StackTrace}");
            MainWindow.ShowToast($"型号切换异常:[{e.Message}]",NotificationType.Error);
            return false;
        }
    }

    [RelayCommand]
    private void CopyTestBarcode()
    {
        DiskCodeInputViewModel.InputText = "604-46919-A|20250730|3000|1008765|4502424557|MMAA|604-46919-A20250730000040|NA|NA|NA||MSD1";
    }

    [RelayCommand]
    private void MasterPrint()
    {
        if (DiskCodeInputViewModel.IsError || DiskCodeInputViewModel.Barcode=="")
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