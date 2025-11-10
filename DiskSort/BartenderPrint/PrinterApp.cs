using System.Diagnostics;
using System.Drawing.Printing;
using BarTender;
using INET.Tools;
using ZC.IOC;
using Image = System.Drawing.Image;

namespace DiskSortMachine.APP.BartenderPrint
{
    /// <summary>
    /// 使用BarTender软件控制打标机/打印机
    /// </summary>
    public class PrinterApp : IDisposable
    {
        private AppLogger logger;
        /// <summary>
        /// The BarTender 打印引擎
        /// </summary>
        BarTender.Application btapp;
        /// <summary>
        /// 模板控制类
        /// </summary>
        public Format? Format { get; private set; }
        // public static Printer Instance = new Printer();
        /// <summary>
        /// 打标模板文件的路径
        /// </summary>
        public string Path;
        /// <summary>
        /// 模板预览图
        /// </summary>
        public Image PrintImage;
        //public Dictionary<string, string> ParamsDic;//变量
        /// <summary>
        /// 变量
        /// </summary>
        public List<(string, string)> ParamsList;
        /// <summary>
        /// 当前打印机状态
        /// </summary>
        public PrintStateEnum CurrentState = PrintStateEnum.未初始化;
        /// <summary>
        /// 当前使用的打印机
        /// </summary>
        public string PrinterName;
        
        /// <summary>
        /// </summary>
        /// <param name="path"></param>
        /// <param name="printerName"></param>
        public PrinterApp( 
           [Inject(Name = "Printer")] AppLogger  logger
            )
        {
            this.logger = logger;
            btapp ??= new BarTender.Application();
        }
        
        /// <summary>
        /// 打开打印机
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public PrintStateEnum OpenFormat()
        {
            try
            {
                 CurrentState = PrintStateEnum.未初始化;
                ParamsList = new List<(string, string)>();
                Format?.Close();
                Format = btapp.Formats.Open(Path,true,"");
            
                if (Format != null)
                {
                    PrinterName = Format.Printer;
                    CurrentState = PrintStateEnum.就绪;
                }
            }
            catch (Exception ex)
            {
                Format = null;
                CurrentState = PrintStateEnum.未初始化;
                logger.Error($"初始化打印机失败![{ex.Message}]");
                if (ex.InnerException != null)
                {
                    logger.Error($"内部错误[{ex.InnerException.Message}]");
                }
            }
            return CurrentState;
        }

        // 获取打印机状态的方法
        static PrinterStatus GetPrinterStatus(string printerName)
        {
            PrinterSettings printerSettings = new PrinterSettings();
            printerSettings.PrinterName = printerName;

            // 判断打印机是否准备就绪
            if (printerSettings.IsValid)
            {
                return PrinterStatus.Ready;
            }
            else
            {
                return PrinterStatus.NotReady;
            }
        }

        // 打印机状态枚举
        public enum PrinterStatus
        {
            Ready,
            NotReady
        }
        /// <summary>
        /// 修改模板参数
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        public void ChangeParams(string key, string value)
        {
            if (Format == null)
            {
                return;
            }

            try
            {
                Format.SetNamedSubStringValue(key, value);
            }
            catch (Exception e)
            {
               logger.Error($"刷新打印变量失败:模板中不存在 [{key}] ");
            }
         
            //RefreshParams();
        }
        /// <summary>
        /// 根据索引改变参数
        /// </summary>
        /// <param name="index"></param>
        /// <param name="value"></param>
        public void ChangeParams(int index, string value)
        {
            var key = ParamsList[index].Item1;
            ChangeParams(key, value);
        }
        /// <summary>
        /// 改变打印机
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public PrintStateEnum ChangePrinter(string name)
        {
            if (!IsExistPrinter(name))
            {
                CurrentState = PrintStateEnum.查找打印机失败;
                return CurrentState;
            }
            CurrentState = PrintStateEnum.就绪;
            Format.PrintSetup.Printer = name;
            return CurrentState;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="identicalCopys">完全一样的复制次数</param>
        /// <param name="serializedCopys">序列化复制次数</param>
        public bool Print(out string message, int timeout = 10000, int identicalCopys = 1, int serializedCopys = 1)
        {
            Stopwatch sw1 = Stopwatch.StartNew();
            message = "";
            if (Format == null)
            {
                message = "未加载打印模板,无法打印!";
                return false;
            }
            if (CurrentState != PrintStateEnum.就绪)
            {
                message = "当前状态未就绪,无法打印!";
                return false;
            }
            Format.PrintSetup.IdenticalCopiesOfLabel = 1;
            Format.PrintSetup.NumberSerializedLabels = 1;
            //format.UseDatabase = true;
            sw1.Stop();
            logger.Info($"打印前置准备耗时 ...[{sw1.Elapsed.TotalSeconds}]");
            //CurrentState = PrintStateEnum.打印中;
            logger.Info("开始打印 ...");
            Stopwatch sw = Stopwatch.StartNew();
            //format.Print("Test01",false,-1,out  var msg);
               Format.Print("",false, -1,out var msg);
           //BtPrintResult result = format.Print("",false,-1,out var msg);
            
            //format.Print()
            sw.Stop();
            
            logger.Info($"打印完成 ...耗时{sw.Elapsed.TotalSeconds}");
            string messageString = "";
            bool res = true;
            /*
            foreach (Message m in msg)
            {
                //假如有错误，则输出错误信息
                if (m.ID == 1750)
                {
                    continue;
                }
                if (m.ID == 1100)
                {
                    continue;
                }
                //假如有错误，则输出错误信息
                if (m.Severity == MessageSeverity.Error)
                {
                    messageString += "\n" + m.Text;
                    res = false;
                }
            }
            */
            
            message = messageString;
            CurrentState = PrintStateEnum.就绪;
            return true;
        }

        public void Close()
        {
            Format?.Close();
            btapp?.Quit(BarTender.BtSaveOptions.btDoNotSaveChanges);
        }
        public bool IsExistPrinter(string printer)
        {
            List<string> printers = new ();
            
            foreach (string printerItem in PrinterSettings.InstalledPrinters)
            {
                printers.Add(printerItem);
            }

            var result = printers.FirstOrDefault(r => r == printer);
            if (result == null)
            {
                logger.Error($"查找打印机失败!!![{printer}]");
                return false;
            }
            return true;
        }
        public bool IsExistPrinter()
        {
            return IsExistPrinter(PrinterName);
        }
       

        /// <summary>
        /// 清空打印任务
        /// </summary>
        /// <param name="printName"></param>
        /// <param name="state"></param>
        /// <returns></returns>
        public static bool ClearPrintAll(string printName)
        {
            /*  PrintServer myPrintServer = new PrintServer();
              PrintQueue pringQueue;
              try
              {
                  pringQueue = myPrintServer.GetPrintQueue(printName);
                  pringQueue.Refresh();
                  PrintJobInfoCollection allPrintJobs = pringQueue.GetPrintJobInfoCollection();
                  foreach (PrintSystemJobInfo printJob in allPrintJobs)
                  {
                      printJob.Cancel();
                  }
              }
              catch (Exception ex) { return false; }*/
            return true;
        }
        public void Dispose()
        {

            Format?.Close();
            btapp?.Quit();
            btapp?.Quit(BarTender.BtSaveOptions.btDoNotSaveChanges);
            PrintImage?.Dispose();
        }
    }

    public enum PrintStateEnum
    {
        未初始化,
        就绪,
        打印中,
        错误无法打印,
        查找打印机失败,
    }
}