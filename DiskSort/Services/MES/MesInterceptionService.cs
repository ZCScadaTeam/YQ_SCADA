using DiskSortMachine.APP.Config;
using INET.Tools;
using RestSharp;
using System.Text.Json;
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
    private readonly RestClient _client;

    public MesInterceptionService(
        [Inject(Name = "@MES")] AppLogger logger,
        AutoPackageAppConfig config)
    {
        _logger = logger;
        _config = config;
        
        var options = new RestClientOptions(_config.Mes.BaseUrl)
        {
            MaxTimeout = _config.Mes.Timeout
        };
        _client = new RestClient(options);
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
                Pipeline = "11",
                Side = "A",
                Sum = sum.ToString(),
                Count = "10"
            };

            _logger.Info($"MES拦截请求: {JsonSerializer.Serialize(request)}");

            var restRequest = new RestRequest("/oqc/autoPackLineInterception", Method.Post);
            restRequest.AddJsonBody(request);

            var response = await _client.ExecuteAsync<MesInterceptionResponse>(restRequest, ct);

            if (!response.IsSuccessful)
            {
                _logger.Error($"MES拦截接口调用失败: {response.StatusCode} - {response.ErrorMessage}");
                return false; // 接口失败默认直流
            }

            var data = response.Data;
            if (data == null)
            {
                _logger.Error("MES拦截接口返回数据为空");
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
    public string Bin { get; set; } = string.Empty;
    public string BinUId { get; set; } = string.Empty;
    public DateTime DeviceTime { get; set; }
    public string Station { get; set; } = string.Empty;
    public string Pipeline { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public string Sum { get; set; } = string.Empty;
    public string Count { get; set; } = string.Empty;
}

/// <summary>
/// MES拦截响应模型
/// </summary>
public class MesInterceptionResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}
