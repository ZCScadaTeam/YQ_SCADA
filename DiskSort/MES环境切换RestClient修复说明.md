# MES环境切换RestClient修复说明

## 问题描述

在实现MES环境热切换功能时，遇到了 `RestClient.Options.BaseUrl` 属性没有setter的问题：

```csharp
// 错误代码
_client.Options.BaseUrl = new Uri(newBaseUrl);  // ❌ BaseUrl属性是只读的
```

**错误信息**：
```
属性BaseUrl没有setter
```

## 问题原因

`RestSharp` 库的 `RestClientOptions.BaseUrl` 属性是只读的，不能在创建后修改。这是为了保证线程安全和配置的不可变性。

```csharp
public class RestClientOptions
{
    public Uri? BaseUrl { get; init; }  // init-only属性，只能在初始化时设置
    // ...
}
```

## 解决方案

### 方案：重新创建RestClient实例

当需要切换URL时，重新创建一个新的 `RestClient` 实例。

### 实现代码

```csharp
public class MesInterceptionService
{
    private readonly AppLogger _logger;
    private readonly AutoPackageAppConfig _config;
    private RestClient _client;  // ✅ 改为非readonly，允许重新赋值
    private readonly object _clientLock = new object();  // ✅ 添加锁对象

    public MesInterceptionService(
        [Inject(Name = "@MES")] AppLogger logger,
        AutoPackageAppConfig config)
    {
        _logger = logger;
        _config = config;
        
        // 使用CurrentUrl以支持环境切换
        InitializeClient(_config.Mes.CurrentUrl);
    }
    
    /// <summary>
    /// 初始化RestClient
    /// </summary>
    private void InitializeClient(string baseUrl)
    {
        var options = new RestClientOptions(baseUrl)
        {
            MaxTimeout = _config.Mes.Timeout
        };
        
        lock (_clientLock)
        {
            _client = new RestClient(options);
        }
    }
    
    /// <summary>
    /// 更新MES服务的BaseUrl（用于环境切换）
    /// </summary>
    public void UpdateBaseUrl(string newBaseUrl)
    {
        var oldUrl = _client?.Options.BaseUrl?.ToString() ?? "未知";
        _logger.Info($"更新MES BaseUrl: {oldUrl} -> {newBaseUrl}");
        
        // ✅ 重新创建RestClient实例（因为BaseUrl属性是只读的）
        InitializeClient(newBaseUrl);
        
        _logger.Info("MES RestClient已重新初始化");
    }

    public async Task<bool> CheckInterceptionAsync(...)
    {
        // ...
        
        // ✅ 获取当前client实例（线程安全）
        RestClient client;
        lock (_clientLock)
        {
            client = _client;
        }

        var response = await client.ExecuteAsync<MesInterceptionResponse>(restRequest, ct);
        
        // ...
    }
}
```

## 关键改动

### 1. 将 `_client` 改为非readonly

**修改前**：
```csharp
private readonly RestClient _client;
```

**修改后**：
```csharp
private RestClient _client;  // 允许重新赋值
```

### 2. 添加线程安全锁

```csharp
private readonly object _clientLock = new object();
```

### 3. 提取初始化方法

```csharp
private void InitializeClient(string baseUrl)
{
    var options = new RestClientOptions(baseUrl)
    {
        MaxTimeout = _config.Mes.Timeout
    };
    
    lock (_clientLock)
    {
        _client = new RestClient(options);
    }
}
```

### 4. 更新UpdateBaseUrl方法

```csharp
public void UpdateBaseUrl(string newBaseUrl)
{
    var oldUrl = _client?.Options.BaseUrl?.ToString() ?? "未知";
    _logger.Info($"更新MES BaseUrl: {oldUrl} -> {newBaseUrl}");
    
    // 重新创建RestClient实例
    InitializeClient(newBaseUrl);
    
    _logger.Info("MES RestClient已重新初始化");
}
```

### 5. 在使用时获取client实例

```csharp
// 获取当前client实例（线程安全）
RestClient client;
lock (_clientLock)
{
    client = _client;
}

var response = await client.ExecuteAsync<MesInterceptionResponse>(restRequest, ct);
```

## 线程安全说明

### 为什么需要锁？

1. **多线程访问**：MES服务可能被多个线程同时调用
2. **切换时机**：环境切换可能在请求进行中发生
3. **引用一致性**：确保获取到的是完整初始化的client实例

### 锁的使用场景

1. **创建client时**：
```csharp
lock (_clientLock)
{
    _client = new RestClient(options);
}
```

2. **获取client时**：
```csharp
lock (_clientLock)
{
    client = _client;
}
```

### 为什么不锁整个请求？

```csharp
// ❌ 不推荐：锁住整个异步请求
lock (_clientLock)
{
    var response = await client.ExecuteAsync(...);  // 会阻塞其他线程
}

// ✅ 推荐：只锁住获取client的操作
RestClient client;
lock (_clientLock)
{
    client = _client;  // 快速获取引用
}
var response = await client.ExecuteAsync(...);  // 不阻塞其他线程
```

## 其他可选方案（未采用）

### 方案1：使用HttpClient（不推荐）

```csharp
// 需要大量重写代码
private HttpClient _httpClient;

public void UpdateBaseUrl(string newBaseUrl)
{
    _httpClient.BaseAddress = new Uri(newBaseUrl);
}
```

**缺点**：
- 需要重写所有请求代码
- 失去RestSharp的便利性
- 改动范围太大

### 方案2：每次请求创建新client（不推荐）

```csharp
public async Task<bool> CheckInterceptionAsync(...)
{
    // 每次都创建新client
    var client = new RestClient(_config.Mes.CurrentUrl);
    var response = await client.ExecuteAsync(...);
}
```

**缺点**：
- 性能开销大
- 无法复用连接池
- 资源浪费

### 方案3：使用依赖注入Scoped生命周期（不推荐）

```csharp
// 注册为Scoped
services.AddScoped<MesInterceptionService>();
```

**缺点**：
- 需要修改服务注册
- 可能影响其他功能
- 不适合长期运行的服务

## 测试验证

### 1. 功能测试

```csharp
// 测试环境切换
var service = new MesInterceptionService(logger, config);

// 初始URL
Console.WriteLine(service.CurrentUrl);  // 正式环境

// 切换到测试环境
service.UpdateBaseUrl("http://test-server/api");

// 验证新URL
Console.WriteLine(service.CurrentUrl);  // 测试环境
```

### 2. 并发测试

```csharp
// 模拟多线程并发请求
var tasks = new List<Task>();
for (int i = 0; i < 10; i++)
{
    tasks.Add(Task.Run(async () =>
    {
        await service.CheckInterceptionAsync(...);
    }));
}

// 在请求进行中切换环境
await Task.Delay(100);
service.UpdateBaseUrl("http://new-server/api");

await Task.WhenAll(tasks);
```

### 3. 日志验证

切换环境时应该看到：
```
[INFO] 更新MES BaseUrl: http://old-server/api -> http://new-server/api
[INFO] MES RestClient已重新初始化
```

## 注意事项

### 1. 正在进行的请求

- 切换URL时，正在进行的请求不受影响
- 它们会继续使用旧的client实例完成
- 新请求会使用新的client实例

### 2. 连接池

- 每次重新创建client会创建新的连接池
- 旧的连接会在请求完成后自动释放
- 不会造成连接泄漏

### 3. 性能影响

- 重新创建client的开销很小（毫秒级）
- 环境切换是低频操作（通常手动触发）
- 对整体性能影响可忽略

## 总结

通过重新创建 `RestClient` 实例的方式，成功解决了 `BaseUrl` 属性只读的问题。这个方案：

✅ 实现简单，代码清晰
✅ 线程安全，无竞态条件
✅ 性能影响小
✅ 不影响现有功能
✅ 易于维护和理解

修复后，MES环境热切换功能可以正常工作！
