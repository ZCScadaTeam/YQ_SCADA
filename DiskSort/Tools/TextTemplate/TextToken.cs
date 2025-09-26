namespace AppZC.MgnDu.Core.Tools.TextTemplate;

public class TextToken : ITextToken
{
	public static readonly string DefaulttConstTokenName = "#CONST";

	public TextToken(string name, string? value, bool isConst = false)
	{
		Name = name;
		Value = value;
	}

	public bool IsConst { get; set; }
	public string Name { get; set; }
	public string? Value { get; set; }

	public static TextToken CreateConst(string name, string value)
	{
		return new TextToken(name, value, true);
	}

	public static TextToken CreateConst(string value)
	{
		return new TextToken(DefaulttConstTokenName, value, true);
	}

	public static TextToken CreateVariable(string name, string? value = null)
	{
		return new TextToken(name, value);
	}
}