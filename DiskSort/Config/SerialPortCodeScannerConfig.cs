namespace AppZC.MgnDu.Core.Devices;

public class SerialPortCodeScannerConfig
{
	public SerialPortCodeScannerConfig(string comPort, int baudRate = 9600)
	{
		ComPort = comPort;
		BaudRate = baudRate;
	}

	public string ComPort { get; set; }
	public int BaudRate { get; set; }
}