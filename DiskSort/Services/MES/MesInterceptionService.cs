using DiskSortMachine.APP.Config;
using INET.Tools;
using RestSharp;
using System.Text.Json;
using System.Text.Json.Serialization;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Serives.MES;

/// <summary>
/// MES拦截服务
/// 用于工位三的拦截判断
/// </summary>
public class MesInterceptionService
{
    private readonly AppLogger _logger;
    private readonly AutoPackageAppConfig _config;
    private RestClient _client;
    private readonly object _clientLock = new object();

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
        
        // 重新创建RestClient实例（因为BaseUrl属性是只读的）
        InitializeClient(newBaseUrl);
        
        _logger.Info("MES RestClient已重新初始化");
    }

    /// <summary>
    /// 检查是否需要拦截
    /// </summary>
    /// <param name="bin">挡位号</param>
    /// <param name="binUId">设备ID</param>
    /// <param name="sum">数量</param>
    /// <param name="station">工位</param>
    /// <param name="ct">取消令牌</param>
    /// <returns>true=需要侧流拦截, false=直流放行</returns>
    public async Task<bool> CheckInterceptionAsync(
        byte bin,
        string binUId,
        byte sum,
        string station,
        CancellationToken ct = default)
    {
        try
        {
            var request = new MesInterceptionRequest
            {
                Bin = bin.ToString(),
                BinUId = binUId,
                DeviceTime = DateTime.Now,
                Station = station,
                Pipeline = "1",
                Side = "A",
                Sum = sum.ToString(),
                Count = "10"
            };

            _logger.Info($"MES拦截请求: {JsonSerializer.Serialize(request)}");

            var restRequest = new RestRequest("/oqc/autoPackLineInterception", Method.Post);
            restRequest.AddJsonBody(request);

            // 获取当前client实例（线程安全）
            RestClient client;
            lock (_clientLock)
            {
                client = _client;
            }

            var response = await client.ExecuteAsync<MesInterceptionResponse>(restRequest, ct);

            // 记录原始响应内容（用于调试）
            _logger.Debug($"MES拦截原始响应: {response.Content}");

            if (!response.IsSuccessful)
            {
                _logger.Error($"MES拦截接口调用失败: {response.StatusCode} - {response.ErrorMessage}");
                _logger.Error($"响应内容: {response.Content}");
                return false; // 接口失败默认直流
            }

            var data = response.Data;
            if (data == null)
            {
                _logger.Error("MES拦截接口返回数据为空");
                _logger.Error($"响应内容: {response.Content}");
                return false;
            }

            _logger.Info($"MES拦截响应: Code={data.Code}, Message={data.Message}, Data={data.Data}");

            // message == "ok" 表示需要拦截（侧流）
            if (data.Message == "ok")
            {
                _logger.Info($"MES拦截判断：需要侧流拦截");
                return true;
            }
            else
            {
                _logger.Info($"MES拦截判断：直流放行");
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "MES拦截接口异常");
            return false; // 异常默认直流
        }
    }
}

/// <summary>
/// MES拦截请求模型
/// </summary>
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
    
    [JsonPropertyName("count")]
    public string Count { get; set; } = string.Empty;
}

/// <summary>
/// MES拦截响应模型
/// </summary>
public class MesInterceptionResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
    
    [JsonPropertyName("data")]
    public string Data { get; set; } = string.Empty;
}
