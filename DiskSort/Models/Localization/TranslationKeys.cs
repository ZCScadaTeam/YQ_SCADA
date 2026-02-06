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

    /// <summary>
    /// FlowLine视图文本键
    /// </summary>
    public static class FlowLine
    {
        public const string WePlcStatus = "FlowLine.WePlcStatus";
        public const string TodayFlowCount = "FlowLine.TodayFlowCount";
        public const string Station1 = "FlowLine.Station1";
        public const string Station2 = "FlowLine.Station2";
        public const string FlowRecords = "FlowLine.FlowRecords";
        public const string LogRecords = "FlowLine.LogRecords";
        public const string Time = "FlowLine.Time";
        public const string Index = "FlowLine.Index";
        public const string Bin = "FlowLine.Bin";
        public const string Barcode = "FlowLine.Barcode";
        public const string Quantity = "FlowLine.Quantity";
        public const string Direction = "FlowLine.Direction";
    }

    /// <summary>
    /// PackageMachine视图文本键
    /// </summary>
    public static class PackageMachine
    {
        public const string AutoPlcStatus = "PackageMachine.AutoPlcStatus";
        public const string TodayProcessedCount = "PackageMachine.TodayProcessedCount";
        public const string SuccessCount = "PackageMachine.SuccessCount";
        public const string FailCount = "PackageMachine.FailCount";
        public const string CurrentPackageInfo = "PackageMachine.CurrentPackageInfo";
        public const string BinNumber = "PackageMachine.BinNumber";
        public const string MesRecords = "PackageMachine.MesRecords";
        public const string LogRecords = "PackageMachine.LogRecords";
        public const string PipelineName = "PackageMachine.PipelineName";
        public const string SideCode = "PackageMachine.SideCode";
    }

    /// <summary>
    /// Scanner视图文本键
    /// </summary>
    public static class Scanner
    {
        public const string ScannerStatus = "Scanner.ScannerStatus";
        public const string TodayScanCount = "Scanner.TodayScanCount";
        public const string SuccessCount = "Scanner.SuccessCount";
        public const string FailCount = "Scanner.FailCount";
        public const string RecentScan = "Scanner.RecentScan";
        public const string ScanData = "Scanner.ScanData";
        public const string ScanTime = "Scanner.ScanTime";
        public const string ScanRecords = "Scanner.ScanRecords";
        public const string ScanContent = "Scanner.ScanContent";
        public const string LogRecords = "Scanner.LogRecords";
    }

    /// <summary>
    /// NgRfid视图文本键
    /// </summary>
    public static class NgRfid
    {
        public const string Title = "NgRfid.Title";
        public const string Description = "NgRfid.Description";
        public const string AutoPlcStatus = "NgRfid.AutoPlcStatus";
        public const string Rfid2Status = "NgRfid.Rfid2Status";
        public const string TodayNgCount = "NgRfid.TodayNgCount";
        public const string WriteSuccess = "NgRfid.WriteSuccess";
        public const string WriteFailed = "NgRfid.WriteFailed";
        public const string CurrentGearNumber = "NgRfid.CurrentGearNumber";
        public const string CurrentDeviceId = "NgRfid.CurrentDeviceId";
        public const string NgWriteRecords = "NgRfid.NgWriteRecords";
        public const string LogTab = "NgRfid.LogTab";
        public const string SerialNumber = "NgRfid.SerialNumber";
        public const string Time = "NgRfid.Time";
        public const string GearNumber = "NgRfid.GearNumber";
        public const string Quantity = "NgRfid.Quantity";
        public const string DeviceId = "NgRfid.DeviceId";
        public const string LineCode = "NgRfid.LineCode";
        public const string StatusColumn = "NgRfid.StatusColumn";
        public const string Message = "NgRfid.Message";
        public const string Level = "NgRfid.Level";
    }
}
