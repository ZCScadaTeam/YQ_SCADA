namespace AppZC.MgnDu.Core.Tools.TextTemplate;

public class TextTemplateTest
{
	public static void Test()
	{
		var template = new AppZC.MgnDu.Core.Tools.TextTemplate.TextTemplate();
		template.TemplateStringTokenSplitChars = " ";
		template.TemplateStringVariableTokenStartChars = "$";
		template.Map["test"] = "测试";
		template.SetTemplateString("START $name $sp $date $sp $tag $sp END");
		template.AddConstToken("啊哈哈");
		template.AddConstToken("test");
		template.AddVariableToken("时间", "默认的空时间");
		var result1 = template.Build(new Dictionary<string, object>
		{
			["$name"] = "test",
			["$date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
			["$tag"] = "test",
			["$sp"] = "|"
		});
		Console.WriteLine(result1.Value);

		var result2 = template.Build(new Dictionary<string, object>
		{
			["$name"] = "test",
			["$date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
			["$tag"] = "test",
			["$sp"] = "",
			["时间"] = "后加的时间" + DateTime.Now.ToString("yyyy")
		});
		Console.WriteLine(result2.Value);
		//3086314YYMMDD 5位数流水号
	}
}