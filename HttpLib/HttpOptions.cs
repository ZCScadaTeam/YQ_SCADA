namespace HttpLib;
public class HttpOptions
{
    public string BaseUrl { get; set; }
    public string Token { get; set; }
    public int Timeout { get; set; } = 10;
}