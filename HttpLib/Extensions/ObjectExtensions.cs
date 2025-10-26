using System.Text.Json;

namespace HttpLib.Extensions;

public static class ObjectExtensions
{
    public static string ToJson(this object obj)
    {
        if (obj == null) return "null";
        
        try
        {
            return JsonSerializer.Serialize(obj, new JsonSerializerOptions
            {
                WriteIndented = true // 美化缩进
            });
        }
        catch (Exception ex)
        {
            // 遇到序列化异常返回简单描述
            return $"{{ \"SerializationError\": \"{ex.Message}\" }}";
        }
    }
}