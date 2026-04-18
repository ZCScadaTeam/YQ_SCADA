using AppZC.MgnDu.Core.Models;
using CurveCollect.APP.Models;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Views.SystemConfig;

namespace DiskSortMachine.APP;

public class AppGlobal
{
    /// <summary>当前加载的主配置文件完整路径（如 Assets/Configs/AutoPackageConfig.json），供界面保存配置时写入同一路径。</summary>
    public static string AutoPackageConfigJsonPath { get; set; } = "";

    public static WorkRecipe CurrentWorkRecipe{get;set;}
    public static PrintRecipe CurPrintRecipe { get; set; }
    
    public static Formula CurFormula { get; set; }

    /// <summary>工位3最近一次读取到的初拉力（用于打印变量赋值）。</summary>
    public static float? LastOp3InitialPull { get; set; }

    /// <summary>工位3最近一次读取到的末拉力（用于打印变量赋值）。</summary>
    public static float? LastOp3FinalPull { get; set; }
    
    
    public static SystemConfigModel  CurSystemConfig { get; set; }

    /// <summary>螺丝颗数配置已保存并应用（用于通知界面刷新表格行/列）。</summary>
    public static event Action? ScrewCountConfigApplied;

    public static void RaiseScrewCountConfigApplied() => ScrewCountConfigApplied?.Invoke();
    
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
                return Path.Combine("D:\\models", "REEL_DEFAULT_Master.btw");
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
            return Path.Combine("D:\\models", "REEL_DEFAULT_Sub.btw.btw");
        }
    }
}


}