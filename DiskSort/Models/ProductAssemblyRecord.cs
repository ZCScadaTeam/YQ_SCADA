using SqlSugar;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 单件产品从各工位扫码、打螺丝到三工位总成码的完整追溯记录
/// </summary>
[SugarTable(nameof(ProductAssemblyRecord))]
public class ProductAssemblyRecord : IDbModel
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? UpdatedAtUtc { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>料号（PLC D1395）</summary>
    [SugarColumn(Length = 64, IsNullable = true)]
    public string? PartNumber { get; set; }

    /// <summary>产品外观码（全流程唯一关联键，各工位扫码均为同一码）</summary>
    [SugarColumn(Length = 128, IsNullable = true)]
    public string? AppearanceBarcode { get; set; }

    /// <summary>工位1 左枪 JSON 列表</summary>
    [SugarColumn(ColumnDataType = "TEXT", IsNullable = true)]
    public string? Op1LeftScrewsJson { get; set; }

    /// <summary>工位1 右枪 JSON 列表</summary>
    [SugarColumn(ColumnDataType = "TEXT", IsNullable = true)]
    public string? Op1RightScrewsJson { get; set; }

    /// <summary>工位2 打螺丝 JSON 列表</summary>
    [SugarColumn(ColumnDataType = "TEXT", IsNullable = true)]
    public string? Op2ScrewsJson { get; set; }

    /// <summary>工位1 是否完成（PLC D6000=3 请求上载时置 true）</summary>
    public bool Op1StationCompleted { get; set; }

    /// <summary>工位2 是否完成（PLC D6000=3 请求上载时置 true）</summary>
    public bool Op2StationCompleted { get; set; }

    /// <summary>工位3 是否完成（工位3 拉力上载并成功写入总成时置 true）</summary>
    public bool Op3StationCompleted { get; set; }

    /// <summary>工位3 初拉力（工位3 PLC 上载时读取）</summary>
    [SugarColumn(IsNullable = true)]
    public double? Op3InitialPull { get; set; }

    /// <summary>工位3 末拉力（工位3 PLC 上载时读取）</summary>
    [SugarColumn(IsNullable = true)]
    public double? Op3FinalPull { get; set; }

    /// <summary>总成码（三工位流程结束后生成）</summary>
    [SugarColumn(Length = 128, IsNullable = true)]
    public string? AssemblyBarcode { get; set; }
}
