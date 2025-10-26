using Flurl.Http;
namespace HttpLib;
public class HttpHelper
{
    private readonly HttpOptions _options;
    public HttpHelper(HttpOptions options)
    {
        _options = options;
    }
    private IFlurlRequest CreateRequest(string endPoint)
    {
        return $"{_options.BaseUrl}/{endPoint}"
            .WithTimeout(_options.Timeout)
            .WithOAuthBearerToken(_options.Token)
            .WithHeader("User-Agent", "MyHttpClient"); // 🔑 必须加上;
    }
    public async Task<T> GetAsync<T>(string endPoint,object quertParams = null)
    {
        try
        {
            return await CreateRequest(endPoint)
                .SetQueryParams(quertParams)
                .GetJsonAsync<T>();
        }
        catch (FlurlHttpException e)
        {
            throw await HandleError(e);
        }
    }
    public async Task<T> PostAsync<T>(string endPoint, object body = null)
    {
        try
        {
            return await CreateRequest(endPoint)
                .PostJsonAsync(body)
                .ReceiveJson<T>();
        }
        catch (FlurlHttpException e)
        {
            throw await HandleError(e);
        }
    }
    public async Task<T> PutAsync<T>(string endPoint, object body = null)
    {
        try
        {
            return await CreateRequest(endPoint)
                .PutJsonAsync(body)
                .ReceiveJson<T>();
        }
        catch (FlurlHttpException e)
        {
            throw await HandleError(e);
        }
    }
    public async Task<T> DeleteAsync<T>(string endPoint)
    {
        try
        {
            return await CreateRequest(endPoint)
                .DeleteAsync()
                .ReceiveJson<T>();
        }
        catch (FlurlHttpException e)
        {
            throw await HandleError(e);
        }
    }
    private async Task<Exception> HandleError(FlurlHttpException ex)
    {
        var error = await ex.GetResponseStringAsync();
        return new Exception($"HTTP Error: {ex.StatusCode} - {error}");
    }
}