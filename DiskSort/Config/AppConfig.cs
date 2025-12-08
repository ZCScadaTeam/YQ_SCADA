using AppZC.MgnDu.Core.Devices;
using AppZC.MgnDu.Core.Models.Cfg;

namespace DiskSortMachine.APP.Config;

public class AppConfig: OPStationAppConfigBase
{
	public override string OPName { get; set; } = "OP110";
}