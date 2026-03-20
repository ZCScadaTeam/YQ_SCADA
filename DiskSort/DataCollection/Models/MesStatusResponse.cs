using System.Text.Json.Serialization;

namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// MES 设备状态上传响应
/// </summary>
public class MesStatusResponse
{
    [JsonPropertyName("returnCode")]
    public string ReturnCode { get; set; } = string.Empty;

    [JsonPropertyName("returnMesg")]
    public string ReturnMesg { get; set; } = string.Empty;

    /// <summary>
    /// returnCode == "0" 即成功
    /// </summary>
    public bool IsSuccess => string.Equals(ReturnCode, "0", StringComparison.OrdinalIgnoreCase);
}

