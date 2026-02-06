namespace DiskSortMachine.APP.Models.Localization;

/// <summary>
/// 提供类型安全的翻译键访问
/// 所有键名与JSON资源文件结构保持一致
/// </summary>
public static class TranslationKeys
{
    /// <summary>
    /// 通用文本键
    /// </summary>
    public static class Common
    {
        public const string Save = "Common.Save";
        public const string Cancel = "Common.Cancel";
        public const string Confirm = "Common.Confirm";
        public const string Delete = "Common.Delete";
        public const string Close = "Common.Close";
        public const string Yes = "Common.Yes";
        public const string No = "Common.No";
        public const string OK = "Common.OK";
        public const string Error = "Common.Error";
        public const string Warning = "Common.Warning";
        public const string Info = "Common.Info";
        public const string Success = "Common.Success";
    }

    /// <summary>
    /// 导航相关文本键
    /// </summary>
    public static class Navigation
    {
        public const string Title = "Navigation.Title";
        public const string NavigationLabel = "Navigation.Navigation";
        public const string MainPage = "Navigation.MainPage";
        public const string ProductConfig = "Navigation.ProductConfig";
        public const string ProductionRecord = "Navigation.ProductionRecord";
        public const string AlarmRecord = "Navigation.AlarmRecord";
        public const string RealtimeLog = "Navigation.RealtimeLog";
        public const string PlcMonitor = "Navigation.PlcMonitor";
        public const string GearConfig = "Navigation.GearConfig";
        public const string SystemConfig = "Navigation.SystemConfig";
        public const string Operations = "Navigation.Operations";
        public const string ManualPrint = "Navigation.ManualPrint";
    }

    /// <summary>
    /// 状态相关文本键
    /// </summary>
    public static class Status
    {
        public const string Connected = "Status.Connected";
        public const string Disconnected = "Status.Disconnected";
        public const string SystemReady = "Status.SystemReady";
        public const string AllDevicesConnected = "Status.AllDevicesConnected";
        public const string DevicesNotConnected = "Status.DevicesNotConnected";
        public const string PartialDevicesConnected = "Status.PartialDevicesConnected";
        public const string AutoPlc = "Status.AutoPlc";
        public const string WeFlowPlc = "Status.WeFlowPlc";
    }

    /// <summary>
    /// MES环境相关文本键
    /// </summary>
    public static class MesEnvironment
    {
        public const string Production = "MesEnvironment.Production";
        public const string Test = "MesEnvironment.Test";
        public const string Switch = "MesEnvironment.Switch";
        public const string Label = "MesEnvironment.Label";
    }

    /// <summary>
    /// 语言相关文本键
    /// </summary>
    public static class Language
    {
        public const string Title = "Language.Title";
        public const string Switch = "Language.Switch";
        public const string Chinese = "Language.Chinese";
        public const string English = "Language.English";
        public const string Thai = "Language.Thai";
        public const string Malay = "Language.Malay";
        public const string SwitchSuccess = "Language.SwitchSuccess";
        public const string SwitchFailed = "Language.SwitchFailed";
    }

    /// <summary>
    /// 统一模式视图Tab标题文本键
    /// </summary>
    public static class UnifiedMode
    {
        public const string FlowLineData = "UnifiedMode.FlowLineData";
        public const string PackageMachineData = "UnifiedMode.PackageMachineData";
        public const string ScannerData = "UnifiedMode.ScannerData";
        public const string NgRfidRecord = "UnifiedMode.NgRfidRecord";
        public const string RfidTest = "UnifiedMode.RfidTest";
    }

    /// <summary>
    /// 操作按钮文本键
    /// </summary>
    public static class Actions
    {
        public const string ClearRecords = "Actions.ClearRecords";
        public const string ClearLogs = "Actions.ClearLogs";
        public const string ResetStatistics = "Actions.ResetStatistics";
    }

    /// <summary>
    /// 消息文本键
    /// </summary>
    public static class Messages
    {
        public const string Uploaded = "Messages.Uploaded";
        public const string UploadSuccess = "Messages.UploadSuccess";
        public const string ScanSuccess = "Messages.ScanSuccess";
        public const string ScanFailed = "Messages.ScanFailed";
        public const string WriteSuccess = "Messages.WriteSuccess";
        public const string WriteFailed = "Messages.WriteFailed";
        public const string Ready = "Messages.Ready";
    }
}
