using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Tools;
using INET.Tools;
using Newtonsoft.Json;
using RestSharp;
using ZC.IOC;

namespace DiskSortMachine.APP.HttpDemo;

public class ResponseResult
{
    public bool IsSuccess { get; set; }
    public string Err { get; set; }

    public string nextProcessCode { get; set; }
}

public class HttpClientHelper
{
    private readonly RestClient _client;
    
    private readonly AppConfig _config;
    
    private readonly AppLogger _logger;


    public string UrlBase
    {
        get
        {
            if (_config?.UrlBase != null) return _config.UrlBase;
            return "";
        }
    }

    public HttpClientHelper(RestClient client
    , [Inject(Name = "HttpClientHelper")]AppLogger logger,
    AppConfig appConfig)
    {
        _client = client;
        _config = appConfig;
        _logger = logger;
    }

    public async Task<RestResponse> SendPostRequestAsync<T>(string url, T dto) where T : class
    {
        //LogMgr.LocalConfig.AddMesDebug($"请求路径:{url}");
        var requestId = Guid.NewGuid().ToString(); // 生成唯一请求 ID
        var request = new RestRequest(url, Method.Post);
        request.AddJsonBody(dto);
        try
        {
            var jsonBody = request.AddJsonBody(dto);
            // jsonBody?.ToString();
            var jsonString = dto?.ToJsonString();
           _logger.Debug($"请求ID:[{requestId}]路径:{url}，参数:{jsonString}");
            var response = await _client.ExecuteAsync(request);
            _logger.Debug($"ID:[{requestId}]获取响应:{response?.Content}");
            if (response != null && response.ResponseStatus == ResponseStatus.TimedOut) response.ErrorMessage = $"请求ID:[{requestId}]:Mes超时";
            //LogMgr.LocalConfig.AddMesDebug($"请求完成");
            return response;
        }
        catch (Exception ex)
        {
            _logger.Error($"ID:[{requestId}]请求失败: {ex.Message}");
            //throw ;
            return null;
        }
    }

    public RestResponse SendPostRequest<T>(string url, T dto) where T : class
    {
        //LogMgr.LocalConfig.AddMesDebug($"请求路径:{url}");
        var requestId = Guid.NewGuid().ToString(); // 生成唯一请求 ID
        var request = new RestRequest(url, Method.Post)
        {
            Method = Method.Post
        };
        request.AddJsonBody(dto);
        try
        {
           // LogMgr.Instance.AddMesDebug($"ID:[{requestId}]请求路径:{url}，参数:{dto?.ToJsonString()}");
            var response = _client.Execute(request);
            //  _logger.Debug($"ID:[{requestId}]获取响应:{response?.Content}");
            //LogMgr.LocalConfig.AddMesDebug($"请求完成");
            return response;
        }
        catch (Exception ex)
        {
            _logger.Error($"ID:[{requestId}]请求失败: {ex.Message}");
            return null;
        }
    }

    // 通用GET请求
    public async Task<RestResponse> SendGetRequestAsync(string url, Dictionary<string, object> parameters = null)
    {
        //LogMgr.LocalConfig.AddMesDebug($"请求路径: {url}");
        var requestId = Guid.NewGuid().ToString(); // 生成唯一请求 ID
        var request = new RestRequest(url);
        //request.AddParameter<>("code", "tempSN");
        if (parameters != null)
            foreach (var param in parameters)
                //value转化为string类型
                request.AddParameter(param.Key, param.Value.ToString());

        try
        {
            _logger.Info($"ID:[{requestId}]请求路径:{url}，参数:{parameters?.ToJsonString()}");
            var response = await _client.ExecuteAsync(request);
            if (url.Contains("/processData/getWorkOrder") == false)
            {
                //  _logger.Debug($"ID:[{requestId}]获取响应:{response?.Content}");
            }

            if (response.ResponseStatus == ResponseStatus.TimedOut) response.ErrorMessage = "请求Mes超时";
            return response;
        }
        catch (Exception ex)
        {
            _logger.Error($"ID:[{requestId}]请求失败: {ex.Message}");
            throw;
        }
    }

    public RestResponse SendGetRequest(string url, Dictionary<string, object> parameters = null)
    {
        //LogMgr.LocalConfig.AddMesDebug($"请求路径: {url}");
        var requestId = Guid.NewGuid().ToString(); // 生成唯一请求 ID
        var request = new RestRequest(url);
        //request.AddParameter<>("code", "tempSN");
        if (parameters != null)
            foreach (var param in parameters)
                //value转化为string类型
                request.AddParameter(param.Key, param.Value.ToString());

        try
        {
            _logger.Debug($"ID:[{requestId}]请求路径:{url}，参数:{parameters?.ToJsonString()}");
            var response = _client.Execute(request);
            //  _logger.Debug($"ID:[{requestId}]获取响应:{response?.Content}");
            if (response.ResponseStatus == ResponseStatus.TimedOut) response.ErrorMessage = "请求Mes超时";
            return response;
        }
        catch (Exception ex)
        {
           _logger.Error($"ID:[{requestId}]请求失败: {ex.Message}");
            throw;
        }
    }


    public ResultDto AnalyzeResponse(RestResponse response)
    {
        if (response == null) return null;

        var resultDto = new ResultDto();
        var msg = string.Empty;
        var isSuccessful = response.IsSuccessful;
        var result = false;
        try
        {
            if (isSuccessful)
            {
                var content = response.Content;
                resultDto = JsonConvert.DeserializeObject<ResultDto>(content);
                msg = resultDto.message;
            }
            else
            {
                  _logger.Error($"请求错误：{response.ErrorMessage}");
                resultDto.message = $"{response.ErrorMessage}";
                msg = "请求错误";
            }
        }
        catch (Exception e)
        {
              _logger.Error($"解析进站响应错误:{e.Message}");
        }
        return resultDto;
    }
}