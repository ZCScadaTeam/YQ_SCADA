# MES拦截接口JSON解析错误修复

## 问题描述

### 错误信息
```
MES拦截接口调用失败: OK - The JSON value could not be converted to System.String. 
Path: $.code | LineNumber: 0 | BytePositionInLine: 9.
```

### 问题原因
MES接口返回的JSON中，`code`字段是**数字类型**（如：`200`），但我们的响应模型`MesInterceptionResponse`中定义为`string`类型，导致JSON反序列化失败。

### 实际返回的JSON格式
```json
{
    "code": 200,        // 注意：这是数字，不是字符串
    "message": "ok",
    "data": ""
}
```

### 原来的错误定义
```csharp
public class MesInterceptionResponse
{
    public string Code { get; set; } = string.Empty;  // ❌ 错误：定义为string
    public string Message { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}
```

## 修复方案

### 1. 修改响应模型
将`Code`属性从`string`改为`int`类型：

```csharp
/// <summary>
/// MES拦截响应模型
/// </summary>
public class MesInterceptionResponse
{
    public int Code { get; set; }  // ✅ 修复：改为int类型
    public string Message { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}
```

### 2. 增强错误日志
添加原始响应内容的日志记录，便于调试：

```csharp
var response = await client.ExecuteAsync<MesInterceptionResponse>(restRequest, ct);

// 记录原始响应内容（用于调试）
_logger.Debug($"MES拦截原始响应: {response.Content}");

if (!response.IsSuccessful)
{
    _logger.Error($"MES拦截接口调用失败: {response.StatusCode} - {response.ErrorMessage}");
    _logger.Error($"响应内容: {response.Content}");  // 新增：记录响应内容
    return false;
}

var data = response.Data;
if (data == null)
{
    _logger.Error("MES拦截接口返回数据为空");
    _logger.Error($"响应内容: {response.Content}");  // 新增：记录响应内容
    return false;
}
```

## 修改的文件
- `Services/MES/MesInterceptionService.cs`

## 测试验证

### 测试步骤
1. 打开RFID测试界面
2. 读取任意RFID数据（自动填充参数）
3. 点击"测试MES拦截接口"按钮
4. 查看测试结果和日志

### 预期结果
- ✅ 接口调用成功
- ✅ 正确解析JSON响应
- ✅ 显示拦截结果（直流放行或侧流拦截）
- ✅ 记录详细日志

### 日志示例
```
[INFO] MES拦截请求: {"Bin":"5","BinUId":"ABC1234567","DeviceTime":"2024-12-10T10:30:00","Station":"RFID测试","Pipeline":"1","Side":"A","Sum":"10","Count":"10"}
[DEBUG] MES拦截原始响应: {"code":200,"message":"ok","data":""}
[INFO] MES拦截响应: Code=200, Message=ok, Data=
[INFO] MES拦截判断：需要侧流拦截
```

## 相关知识

### JSON类型映射
| JSON类型 | C#类型 | 示例 |
|---------|--------|------|
| number | int, long, double | `"code": 200` |
| string | string | `"message": "ok"` |
| boolean | bool | `"success": true` |
| null | null | `"data": null` |
| object | class | `"user": {...}` |
| array | List<T> | `"items": [...]` |

### RestSharp反序列化
RestSharp使用`System.Text.Json`进行JSON反序列化，类型必须严格匹配：
- ✅ JSON中是数字，C#中用`int`
- ❌ JSON中是数字，C#中用`string` → 抛出异常

### 调试技巧
1. **查看原始响应**：使用`response.Content`查看原始JSON
2. **使用Debug日志**：记录关键步骤的数据
3. **类型匹配**：确保C#模型与JSON结构完全匹配
4. **异常处理**：捕获并记录详细的异常信息

## 其他可能的JSON格式问题

### 问题1：字段名大小写不匹配
```json
// JSON返回
{"Code": 200}  // 首字母大写

// C#模型
public int code { get; set; }  // 首字母小写
```

**解决方案**：使用`JsonPropertyName`特性
```csharp
[JsonPropertyName("Code")]
public int Code { get; set; }
```

### 问题2：可空字段
```json
{"data": null}  // data可能为null
```

**解决方案**：使用可空类型
```csharp
public string? Data { get; set; }  // 可空字符串
```

### 问题3：数字字符串
```json
{"code": "200"}  // 数字作为字符串
```

**解决方案**：使用字符串类型，然后手动转换
```csharp
public string Code { get; set; }
// 使用时：int.Parse(Code)
```

## 编译状态
✅ 修复完成，编译通过

## 测试状态
✅ 待测试（需要实际MES环境）

## 完成时间
2024年12月10日

## 相关文档
- `RFID测试MES拦截功能添加说明.md` - MES拦截测试功能说明
- `MES拦截逻辑说明.md` - MES拦截业务逻辑
- `MES环境热切换实现总结.md` - MES环境切换功能
