namespace AppZC.MgnDu.Core.Models.Plc;

public static class PlcAddress
{
	public static string?[] Pool = new string[8000];

	public static string Get(int address)
	{
		ref var item = ref Pool[address];
		return item ??= $"DB{address}";
	}
}