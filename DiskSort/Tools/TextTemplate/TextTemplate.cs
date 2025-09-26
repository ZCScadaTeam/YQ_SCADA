using System.Text;
using ZC;

namespace AppZC.MgnDu.Core.Tools.TextTemplate;

public class TextTemplate
{
	private readonly List<TextToken> _tokens = [];

	private StringBuilder? _sharedBuilder = new();
	public string TemplateStringTokenSplitChars { get; set; } = " ";
	public string TemplateStringVariableTokenStartChars { get; set; } = "!";

	public Dictionary<string, string> Map { get; set; } = [];
	public IEnumerable<ITextToken> Tokens => _tokens;
	public bool ConstValueUseMap { get; set; }
	public string TemplateString { get; private set; } = string.Empty;

	public TextTemplate SetTemplateString(string template)
	{
		_tokens.Clear();
		var chunks = template.Split(TemplateStringTokenSplitChars);
		foreach (var chunk in chunks)
		{
			if (chunk.Length == 0)
				continue;
			_tokens.Add(chunk.StartsWith(TemplateStringVariableTokenStartChars)
				? new TextToken(chunk[TemplateStringVariableTokenStartChars.Length..], null)
				: new TextToken(TextToken.DefaulttConstTokenName, chunk));
		}

		TemplateString = template;
		return this;
	}

	public Result<string> Build(Dictionary<string, object?> vars)
	{
		StringBuilder builder;
		var isUsingSharedBuilder = false;
		lock (this)
		{
			if (_sharedBuilder != null)
			{
				builder = _sharedBuilder;
				_sharedBuilder = null;
				isUsingSharedBuilder = true;
			}
			else
			{
				builder = new StringBuilder();
			}
		}

		try
		{
			builder.Clear();
			for (var i = 0; i < _tokens.Count; i++)
			{
				var token = _tokens[i];
				var isConstToken = token.IsConst;
				string? value;
				if (isConstToken)
				{
					value = token.Value;
				}
				else
				{
					vars.TryGetValue(token.Name, out var val);
					value = val?.ToString() ?? token.Value;
				}

				if (value == null) return Result.Err<string>($"变量 {i}: {token.Name} 未找到 值！");

				if (isConstToken == false || ConstValueUseMap)
				{
					var startPosition = builder.Length;
					builder.Append(value);
					foreach (var (from, to) in Map) builder.Replace(from, to, startPosition, builder.Length - startPosition);
				}
				else
				{
					builder.Append(value);
				}
			}

			return Result.Ok(builder.ToString());
		}
		finally
		{
			if (isUsingSharedBuilder) _sharedBuilder = builder;
		}
	}

	public TextTemplate AddConstToken(string name, string value)
	{
		_tokens.Add(new TextToken(name, value, true));
		return this;
	}

	public TextTemplate AddConstToken(string value)
	{
		_tokens.Add(new TextToken(TextToken.DefaulttConstTokenName, value, true));
		return this;
	}

	public TextTemplate AddVariableToken(string name, string? value = null)
	{
		_tokens.Add(new TextToken(name, value));
		return this;
	}

	public TextTemplate ClearTokens()
	{
		_tokens.Clear();
		return this;
	}
}