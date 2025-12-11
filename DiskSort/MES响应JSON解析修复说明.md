# MES响应JSON解析修复说明

## 问题描述

用户反馈MES接口返回的响应只能解析到 `code: 0`，其他字段（`message`、`data`）都是 `null`。

## 根本原因

**JSON属性名大小写不匹配**导致反序列化失败：

- **MES返回的JSON**：使用小写驼峰命名（camelCase）
  ```json
  {
    "code": 0,
    "message": "ok",
    "data": "..."
  }
  ```

- **C#模型定义**：使用大写帕斯卡命名（PascalCase）
  ```csharp
  public class MesResponse
  {
      public int Code { get; set; }
      public string? Message { get; set; }
      public string? Data { get; set; }
  }
  ```

- **问题**：`System.Text.Json.JsonSerializer` 默认是**大小写敏感**的，无法自动匹配字段名
- **结果**：只有 `Code` 能获取到默认值0（int的默认值），其他字段都是null

## 解决方案

使用 `[JsonPropertyName]` 特性显式指定JSON字段名，确保正确映射。

### 1. MesPrintService.cs

**修复前**：
```csharp
public class MesResponse
{
    public int Code { get; set; }
    public string? Message { get; set; }
    public string? Data { get; set; }
}
```

**修复后**：
```csharp
using System.Text.Json.Serialization;

public class MesResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
    
    [JsonPropertyName("data")]
    public string? Data { get; set; }
}
```

### 2. MesInterceptionService.cs

**修复响应模型**：
```csharp
public class MesInterceptionResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
    
    [JsonPropertyName("data")]
    public string Data { get; set; } = string.Empty;
}
```

**修复请求模型**：
```csharp
public class MesInterceptionRequest
{
    [JsonPropertyName("bin")]
    public string Bin { get; set; } = string.Empty;
    
    [JsonPropertyName("binUId")]
    public string BinUId { get; set; } = string.Empty;
    
    [JsonPropertyName("deviceTime")]
    public DateTime DeviceTime { get; set; }
    
    [JsonPropertyName("station")]
    public string Station { get; set; } = string.Empty;
    
    [JsonPropertyName("pipeline")]
    public string Pipeline { get; set; } = string.Empty;
    
    [JsonPropertyName("side")]
    public string Side { get; set; } = string.Empty;
    
    [JsonPropertyName("sum")]
    public string Sum { get; set; } = string.Empty;
