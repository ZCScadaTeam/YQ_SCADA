using AppZC.MgnDu.Core.Models;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Views.SystemConfig;
using DiskSortMachine.APP.Views.Curves.Model;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace DiskSortMachine.APP;

public class Global
{
    
    public static WorkRecipe CurrentWorkRecipe{get;set;}
    public static PrintRecipe CurMasterPrintRecipe { get; set; }
    
    public static PrintRecipe CurSubPrintRecipe { get; set; }
    
    public static Formula CurFormula { get; set; }
    
    public static SystemConfigModel  CurSystemConfig { get; set; }
    
    public static string PCName { get; set; }= Environment.MachineName;
    
    public  const string MyPCName ="YWH";
    
    public  const string UserLogName ="UserLog";

    public static bool IsYwh => MyPCName == PCName;
    
    public static string DefaultMasterBtwPath {
        get
        {
            if (IsYwh)
            {
                return Path.Combine("E:\\中昌项目\\0001芯凯杰项目\\分盘机软件\\标签模板", "REEL_DEFAULT_Master.btw");
            }
            else
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YWH");
            }
        }
    }
    
    public static string DefaultSubBtwPath {
    get
    {
        if (IsYwh)
        {
            return Path.Combine("E:\\中昌项目\\0001芯凯杰项目\\分盘机软件\\标签模板", "REEL_DEFAULT_Sub.btw.btw");
        }
        else
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YWH");
        }
    }
}


}