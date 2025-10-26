using System.Net.Sockets;
using ZC.Net.Sockets;

namespace DiskSortMachine.APP.Config;

public class KeyenceMarkPrinterConfig : IDzMarkPrinterConfig
{
	public KeyenceMarkPrinterConfig(string ipAddress, int port)
	{
		IpAddress = ipAddress;
		Port = port;
	}

	public KeyenceMarkPrinterConfig()
	{
		
	}

	public string IpAddress { get; set; } = null!;
	public int Port { get; set; }
}
public interface IDzMarkPrinterConfig : IIpNetSocketConfig
{
	ProtocolType IIpNetSocketConfig.Type => ProtocolType.Tcp;
}