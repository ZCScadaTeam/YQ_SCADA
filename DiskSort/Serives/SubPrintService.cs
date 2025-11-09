using System.Text;
using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using AppZC.MgnDu.Core.Tools.TextTemplate;
using AutoTF;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using ZC;
using ZC.IOC;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace DiskSortMachine.APP.Serives;

public class SubPrintService : IDisposable
{
    private readonly AppLogger _logger;
    private MarkPrintCodeGenerator _generator;
    public PrintRecipe? PrintFormula { get; set; } = Global.CurSubPrintRecipe;
    public PrinterApp Printer { get; set; }

    private LogViewModel _logViewModel;

    public SubPrintService(
        [Inject(Name = "@子盘打印服务")] AppLogger logger,
        KeyValueStorage keyValueStorage,
        ModelSelectorViewModel modelSelectorViewModel,
        LogViewModel logView,
        [Inject(SpecialName = "子盘打印机")] PrinterApp printer
    )
    {
        Printer = printer;
        _logViewModel = logView;
        _logger = logger;
        _generator = new MarkPrintCodeGenerator
        {
            KeyValueStorage = keyValueStorage
        };
        modelSelectorViewModel.ModelChanged += ModelSelectorViewModelOnModelChanged;
    }

    private void ModelSelectorViewModelOnModelChanged(Formula? formula)
    {
        try
        {
            if (Global.CurSystemConfig.IsPrintEnabled)
            {
                if (formula != null)
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            PrintRecipe printFormula = formula.MasterPrintFormula;
                            if (Printer.Path != printFormula.BtwPath)
                            {
                                Printer.Path = printFormula.BtwPath;
                                Printer.OpenFormat();
                            }
                        }
                        catch (Exception e)
                        {
                            _logger.Error($"异步切换子盘打印模版异常:{e.Message}");
                        }
                    });
                }
            }
        }
        catch (Exception e)
        {
            _logger.Error($"自动切换打印模版异常:{e.Message}");
        }
    }

    public bool IsNeedPrint { get; set; }
    public string? Barcode { get; private set; } = String.Empty;

    public void ClearBarcode()
    {
        Barcode = "";
    }

    public bool ReflashTemplate(string path)
    {
        Printer.Path = path;
        var stateEnum = Printer.OpenFormat();
        if (stateEnum != PrintStateEnum.就绪)
        {
            return false;
        }

        return true;
    }

    public string GetSerialNumber()
    {
        _generator.Formula = PrintFormula;
        _generator.Variables["分隔符"] = !string.IsNullOrEmpty(PrintFormula.分割符号) ? PrintFormula.分割符号 : " ";
        _generator.Variables["生产日期"] = DateTime.Now.ToString("yyyyMMdd");
        _generator.Variables["当前时间"] = DateTime.Now;
        try
        {
            _generator.KeyValueStorage!.StartTransaction();
            var setResult = _generator.SetSerial();
            if (setResult.IsError())
            {
                _logger.Error("打码失败！原因={}", setResult.Message);
                return "";
            }

            Result<string> res = _generator.UpdateSerialToDB();
            if (res.IsError())
            {
                _logger.Info($"更新序列号异常:{res.Message}");
                return "";
            }
            _generator.KeyValueStorage!.CommitTransaction();
            var result = _generator.Variables["序列号"]?.ToString();
            return result;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            _generator.KeyValueStorage!.RollbackTransaction();
        }

        return "";
    }

    public PrintInfo GeneratePrintInfo(SubDiskData data = null)
    {
        PrintInfo printInfo = new PrintInfo();
        _generator.Formula = PrintFormula;
        _generator.Variables["分隔符"] = !string.IsNullOrEmpty(PrintFormula.分割符号) ? PrintFormula.分割符号 : " ";
        _generator.Variables["生产日期"] = DateTime.Now.ToString("yyyyMMdd");
        _generator.Variables["当前时间"] = DateTime.Now;

        if (data != null)
        {
            _generator.Variables["PN"] = data.PN;
            _generator.Variables["DC"] = data.DC;
            _generator.Variables["QTY"] = data.QTY;

            _generator.Variables["VC"] = data.VC;
            _generator.Variables["PO"] = data.Po;
            _generator.Variables["LotNo"] = data.LotNo;
            _generator.Variables["ID"] = data.CodeId;
            _generator.Variables["MSD"] = data.MSD;
            _generator.Variables["Type"] = data.Type;

            _generator.Variables["XQty"] = data.X_qTY;
            _generator.Variables["Cavity"] = data.Cavity;
            _generator.Variables["BIN"] = data.Bin;
            _generator.Variables["MPN"] = data.MPN;
        }

        _generator.Templates.Clear();
        foreach (PrintParameter parameter in PrintFormula.Parameters)
        {
            if (parameter.IsCharacterTemplate)
            {
                TextTemplate template = new TextTemplate();
                template.SetTemplateString(parameter.Value);
                _generator.Templates.Add(parameter.Key, template);
            }
        }

        StringBuilder sb = new StringBuilder();
        _generator.KeyValueStorage!.StartTransaction();
        try
        {
            var setResult = _generator.SetSerial();
            if (setResult.IsError())
            {
                _logger.Error("打码失败！原因={}", setResult.Message);
                printInfo.Msg = setResult.Message;
                return printInfo;
            }

            sb.AppendLine("生成打印内容:");
            foreach (PrintParameter printParameter in PrintFormula.Parameters)
            {
                if (printParameter.IsCharacterTemplate)
                {
                    var generateResult = _generator.Generate(printParameter.Key);
                    if (generateResult.IsError())
                    {
                        _logger.Error("打标NG! 码内容生成失败！ {}", generateResult);
                        _generator.KeyValueStorage.RollbackTransaction();
                        printInfo.Msg = $"码内容生成失败:{generateResult.Value}";
                        return printInfo;
                    }

                    _logger.Info("码内容生成={}", generateResult.Value);
                    string code = generateResult.Value;
                    printInfo.ParamsMap[printParameter.Key] = code;
                    sb.AppendLine($"[{printParameter.Key}]:{code}");
                }
                else
                {
                    printInfo.ParamsMap[printParameter.Key] = printParameter.Value;
                    sb.AppendLine($"[{printParameter.Key}]:{printParameter.Value}");
                }

                Result<string> res = _generator.UpdateSerialToDB();
                if (res.IsError())
                {
                    _logger.Info("更新序列号异常:{}", res.Message);
                    printInfo.Msg = $"更新序列号异常:{res.Message}";
                    return printInfo;
                }
                _generator.KeyValueStorage!.CommitTransaction();
            }
        }
        catch (Exception ex)
        {
            _generator.KeyValueStorage.RollbackTransaction();
            _logger.Error(ex);
            printInfo.Msg = $"生成异常:{ex.Message}";
            return printInfo;
        }

        printInfo.PrintOutput = sb.ToString();
        printInfo.IsOK = true;
        return printInfo;
    }

    public bool Print()
    {
        if (IsNeedPrint == false)
        {
            return false;
        }

        if (Global.CurSystemConfig.IsPrintEnabled == false)
        {
            return false;
        }

        if (PrintFormula == null)
        {
            _logger.Error("打印模版配方为空!!!");
            return false;
        }

        if (Printer.Format == null)
        {
            if (string.IsNullOrEmpty(PrintFormula?.BtwPath))
            {
                _logger.Error("打印模版为空...");
                return false;
            }

            Printer.Path = PrintFormula.BtwPath; //  
            var printStateEnum = Printer.OpenFormat();
            if (printStateEnum != PrintStateEnum.就绪)
            {
                _logger.Error("加载打印模版异常...");
                return false;
            }
        }
        else
        {
            if (Printer.Path != PrintFormula.BtwPath)
            {
                Printer.Path = PrintFormula.BtwPath;
                var printStateEnum = Printer.OpenFormat();
                if (printStateEnum != PrintStateEnum.就绪)
                {
                    _logger.Error("重新加载打印模版异常...");
                    return false;
                }
            }
        }

        _logger.Info("触发打标签");
        _generator.Formula = PrintFormula;
        _generator.Variables["分隔符"] = !string.IsNullOrEmpty(PrintFormula.分割符号) ? PrintFormula.分割符号 : " ";
        _generator.Variables["生产日期"] = DateTime.Now.ToString("yyyyMMdd");
        _generator.Variables["当前时间"] = DateTime.Now;
        _generator.Templates.Clear();
        foreach (PrintParameter parameter in PrintFormula.Parameters)
        {
            if (parameter.IsCharacterTemplate)
            {
                TextTemplate template = new TextTemplate();
                template.SetTemplateString(parameter.Value);
                _generator.Templates.Add(parameter.Key, template);
            }
        }

        _generator.KeyValueStorage!.StartTransaction();
        try
        {
            var setResult = _generator.SetSerial();
            if (setResult.IsError())
            {
                _logger.Error("打码失败！原因={}", setResult.Message);
                return false;
            }

            foreach (PrintParameter printParameter in PrintFormula.Parameters)
            {
                if (printParameter.IsCharacterTemplate)
                {
                    var generateResult = _generator.Generate(printParameter.Key);
                    if (generateResult.IsError())
                    {
                        _logger.Error("打标NG! 码内容生成失败！ {}", generateResult);
                        _generator.KeyValueStorage.RollbackTransaction();
                        return false;
                    }

                    _logger.Info("码内容生成={}", generateResult.Value);
                    string code = generateResult.Value;
                    Printer.ChangeParams(printParameter.Key, code);
                    if (printParameter.Key.Contains("SN"))
                    {
                        Barcode = generateResult.Value!;
                    }
                }
                else
                {
                    Printer.ChangeParams(printParameter.Key, printParameter.Value);
                }

                Result<string> res = _generator.UpdateSerialToDB();
                if (res.IsError())
                {
                    _logger.Info("更新序列号异常:{}", res.Message);
                    return false;
                }
            }

            bool result = Printer.Print(out var printResult);
            if (result == false)
            {
                _logger.Error("打码失败！码={},原因={}", Barcode, printResult);
                return false;
            }
            else
            {
                _logger.Info("打码成功！码={}", Barcode);
            }

            _generator.KeyValueStorage!.CommitTransaction();
            IsNeedPrint = false;
        }
        catch (Exception ex)
        {
            _generator.KeyValueStorage.RollbackTransaction();
            _logger.Error(ex);
            return false;
        }

        return true;
    }

    public string GetCodeID(SubDiskData data)
    {
        string serial =   GetSerialNumber();
        _logger.Info($"获取流水号:[{serial}]");
        if (string.IsNullOrEmpty(serial))
        {
            return "";
        }
        string result= $"{data.PN}{DateTime.Now:yyMMdd}{serial}"; 
        return result;
    }

    public bool PrintByData(SubDiskData data)
    {
        /*if (IsNeedPrint == false)
        {
            return false;
        }*/

        if (Global.CurSystemConfig.IsPrintEnabled == false)
        {
            return false;
        }

        if (PrintFormula == null)
        {
            _logger.Error("打印模版配方为空!!!");
            return false;
        }

        if (Printer.Format == null)
        {
            if (string.IsNullOrEmpty(PrintFormula?.BtwPath))
            {
                _logger.Error("打印模版为空...");
                return false;
            }

            Printer.Path = PrintFormula.BtwPath; //  
            var printStateEnum = Printer.OpenFormat();
            if (printStateEnum != PrintStateEnum.就绪)
            {
                _logger.Error("加载打印模版异常...");
                return false;
            }
        }
        else
        {
            if (Printer.Path != PrintFormula.BtwPath)
            {
                Printer.Path = PrintFormula.BtwPath;
                var printStateEnum = Printer.OpenFormat();
                if (printStateEnum != PrintStateEnum.就绪)
                {
                    _logger.Error("重新加载打印模版异常...");
                    return false;
                }
            }
        }

        _logger.Debug("触发打标签");
        try
        {
            Printer.ChangeParams("S01", data.PN);
            Printer.ChangeParams("S02", data.DC);
            Printer.ChangeParams("S03", data.QTY.ToString());
            Printer.ChangeParams("S04", data.VC);
            Printer.ChangeParams("S05", data.Po);
            Printer.ChangeParams("S06", data.LotNo);
            Printer.ChangeParams("S07", data.CodeId);
            Printer.ChangeParams("S08", data.Type);
            Printer.ChangeParams("S09", data.Cavity);
            Printer.ChangeParams("S10", data.Bin);
            Printer.ChangeParams("S11", data.X_qTY.ToString());
            Printer.ChangeParams("S12", data.MSD);
            bool result = Printer.Print(out var printResult);
            if (result == false)
            {
                _logger.Error($"子盘打码失败,原因={printResult}");
                return false;
            }
            _logger.Debug("子盘标签打印成功");
        }
        catch (Exception e)
        {
            _logger.Error($"子盘打码失败！,原因={e.Message},\n异常堆栈:{e.StackTrace}");
            return false;
        }

        return true;
    }

    public void Dispose()
    {
        Printer?.Dispose();
    }
}