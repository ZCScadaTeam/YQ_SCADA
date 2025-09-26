using AppZC.MgnDu.Core.Devices;
using AppZC.MgnDu.Core.Models.Cfg;

namespace AppZC.OP110.Models.Cfg;

public class AppConfig: OPStationAppConfigBase
{
	public required SerialPortCodeScannerConfig CodeScanner { get; set; }
	public  required KeyenceMarkPrinterConfig MarkPrinter { get; set; }
	public override string OPName { get; set; } = "OP110";
}