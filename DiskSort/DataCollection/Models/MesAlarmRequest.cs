using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// MES报警上传请求模型
/// </summary>
public class MesAlarmRequest
{
    /// <summary>
    /// 报警ID
    /// </summary>
    [JsonPropertyName("alarmId")]
    public string AlarmId { get; set; } = string.Empty;

    /// <summary>
    /// 设备ID
    /// </summary>
    [JsonPropertyName("eqptId")]
    public string EqptId { get; set; } = string.Empty;

    /// <summary>
    /// 事件类型：0=报警结束，1=报警发生
    /// </summary>
    [JsonPropertyName("event")]
    public string Event { get; set; } = string.Empty;

    /// <summary>
    /// 事件时间 yyyy-MM-dd HH:mm:ss
    /// </summary>
    [JsonPropertyName("evtTime")]
    public string EvtTime { get; set; } = string.Empty;
}

/// <summary>
/// MES响应模型
/// </summary>
public class MesResponse
{
    /// <summary>
    /// 响应码：0=成功，1=失败
    /// </summary>
    [JsonPropertyName("code")]
    public int Code { get; set; }

    /// <summary>
    /// 响应消息
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// 响应数据（可以是字符串、数组或对象）
    /// </summary>
    [JsonPropertyName("data")]
    public JsonElement? Data { get; set; }

    /// <summary>
    /// 是否成功
    /// </summary>
    [JsonIgnore]
    public bool IsSuccess => Code == 0;
}
