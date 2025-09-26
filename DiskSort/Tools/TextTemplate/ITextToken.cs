namespace AppZC.MgnDu.Core.Tools.TextTemplate;

public interface ITextToken
{
	public bool IsConst { get; }
	public string Name { get; }
	public string? Value { get; }
}