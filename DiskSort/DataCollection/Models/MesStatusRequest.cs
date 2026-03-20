using System.Text.Json.Serialization;

namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// MES 设备状态上传请求（按 procId/eqptId/eqptStat 协议）
/// </summary>
public class MesStatusRequest
{
    [JsonPropertyName("procId")]
    public string ProcId { get; set; } = string.Empty;

    [JsonPropertyName("eqptId")]
    public string EqptId { get; set; } = string.Empty;

    [JsonPropertyName("eqptStat")]
    public string EqptStat { get; set; } = string.Empty;
}

