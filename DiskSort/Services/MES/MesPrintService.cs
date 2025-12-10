using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.HttpDemo;
using DiskSortMachine.APP.Models;
using INET.Tools;
using RestSharp;
using System.Text.Json;
using System.Text.Json.Serialization;
using DiskSortMachine.APP.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.MES;

/// <summary>
/// MES打印服务
/// </summary>
public class MesPrintService
{
    private readonly RestClient _restClient;
    private readonly AutoPackageAppConfig _appConfig;
    private readonly AppLogger _logger;
    
    public MesPrintService(
        RestClient restClient,
        AutoPackageAppConfig appConfig,
        [Inject(Name = "@MES")] AppLogger logger)
    {
        _restClient = restClient;
        _appConfig = appConfig;
        _logger = logger;
    }
    
    /// <summary>
    /// 发送打印请求
    /// </summary>
    public async Task<Result> SendPrintRequestAsync(PackageInfo package, CancellationToken ct = default)
    {
        try
        {
            var url = _appConfig.Mes.AutoSendPrintUrl;
            
            var request = new RestRequest(url, Method.Post);
            request.AddJsonBody(new
            {
                bin = package.BinNumber.ToString(),
                binUId = package.Barcode,
                station = "3",
                pipeline = package.PipelineName,
                side = package.SideCode,
                sum = package.Quantity.ToString(),
                count = "10",
                deviceTime = DateTime.Now,
                factory = "A"
            });
            
            _logger.Info($"发送MES打印请求: Bin={package.BinNumber}, UID={package.Barcode}");
            
            var response = await _restClient.ExecuteAsync(request, ct);
            
            if (!response.IsSuccessful)
            {
                _logger.Error($"MES打印请求失败: {response.StatusCode}, {response.ErrorMessage}");
                return Result.Err($"HTTP {response.StatusCode}: {response.ErrorMessage}");
            }
            _logger.Info($"MES打印请求回复:\n{response.Content}");
            var mesResponse = JsonSerializer.Deserialize<MesResponse>(response.Content ?? "{}");
            
            if (mesResponse == null)
            {
                _logger.Error("MES响应解析失败");
                return Result.Err("响应解析失败");
            }
         
            if (mesResponse.Code == 0 && mesResponse.Message?.ToLower() == "ok")
            {
                _logger.Info($"MES打印请求成功: {mesResponse.Message}");
                return Result.OK;
            }
            
            _logger.Error($"MES打印请求失败: Code={mesResponse.Code}, Message={mesResponse.Message}");
            return Result.Err($"Code={mesResponse.Code}, {mesResponse.Message}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "MES打印请求异常");
            return Result.Err(ex.Message);
        }
    }
    
    /// <summary>
    /// 发送打印结果（成功）
    /// </summary>
    public async Task<Result> SendPrintSuccessAsync(PackageInfo package, CancellationToken ct = default)
    {
        return await SendPrintResultAsync(package, "00", ct);
    }
    
    /// <summary>
    /// 发送打印结果（失败）
    /// </summary>
    public async Task<Result> SendPrintFailureAsync(PackageInfo package, CancellationToken ct = default)
    {
        return await SendPrintResultAsync(package, "01", ct);
    }
    
    /// <summary>
    /// 发送打印结果
    /// </summary>
    private async Task<Result> SendPrintResultAsync(PackageInfo package, string printStatus, CancellationToken ct = default)
    {
        try
        {
            var url = _appConfig.Mes.PacketPrintResultUrl;
            
            var requestBody = new
            {
                binuid = package.Barcode,
                printStatus = printStatus,
                pipeLine = package.PipelineName,
                sideNo = package.SideCode,
                stationNo = "3"
            };
            
            var request = new RestRequest(url, Method.Post);
            request.AddJsonBody(requestBody);
            
            // 记录详细的请求信息
            _logger.Info($"发送MES打印结果请求:");
            _logger.Info($"  URL: {url}");
            _logger.Info($"  请求体: {JsonSerializer.Serialize(requestBody)}");
            _logger.Info($"  binuid={package.Barcode}, printStatus={printStatus}, pipeLine={package.PipelineName}, sideNo={package.SideCode}, stationNo=3");
            
            var response = await _restClient.ExecuteAsync(request, ct);
            
            // 记录响应详情
            _logger.Info($"MES打印结果响应: StatusCode={response.StatusCode}, Content={response.Content}");
            
            if (!response.IsSuccessful)
            {
                _logger.Error($"MES打印结果发送失败: {response.StatusCode}, {response.ErrorMessage}");
                return Result.Err($"HTTP {response.StatusCode}: {response.ErrorMessage}");
            }
            
            var mesResponse = JsonSerializer.Deserialize<MesResponse>(response.Content ?? "{}");
            
            if (mesResponse == null)
            {
                _logger.Error("MES响应解析失败");
                return Result.Err("响应解析失败");
            }
            
            _logger.Info($"MES响应解析: Code={mesResponse.Code}, Message={mesResponse.Message}, Data={mesResponse.Data}");
            
            if (mesResponse.Code == 0)
            {
                _logger.Info($"MES打印结果发送成功: {mesResponse.Message}");
                return Result.OK;
            }
            
            _logger.Error($"MES打印结果发送失败: Code={mesResponse.Code}, Message={mesResponse.Message}, Data={mesResponse.Data}");
            return Result.Err($"Code={mesResponse.Code}, {mesResponse.Message}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "MES打印结果发送异常");
            return Result.Err(ex.Message);
        }
    }
}

/// <summary>
/// MES响应模型
/// </summary>
public class MesResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
    
    [JsonPropertyName("data")]
    public string? Data { get; set; }
}
