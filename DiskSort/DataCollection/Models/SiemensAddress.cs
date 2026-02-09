namespace DiskSort.DataCollection.Models;

/// <summary>
/// 西门子PLC地址模型
/// 表示解析后的PLC地址结构
/// </summary>
public class SiemensAddress
{
    /// <summary>
    /// DB块号 (1-999)
    /// </summary>
    public int DbBlock { get; set; }

    /// <summary>
    /// 字节偏移 (0-65535)
    /// </summary>
    public int ByteOffset { get; set; }

    /// <summary>
    /// 位偏移 (0-7)
    /// </summary>
    public int BitOffset { get; set; }

    /// <summary>
    /// 完整地址字符串 (例如: "DB19.0.0")
    /// </summary>
    public string FullAddress => $"DB{DbBlock}.{ByteOffset}.{BitOffset}";

    /// <summary>
    /// 原始自定义格式地址 (例如: "DBnBit-1900000")
    /// </summary>
    public string? OriginalAddress { get; set; }

    public override string ToString()
    {
        return FullAddress;
    }

    public override bool Equals(object? obj)
    {
        if (obj is SiemensAddress other)
        {
            return DbBlock == other.DbBlock &&
                   ByteOffset == other.ByteOffset &&
                   BitOffset == other.BitOffset;
        }
        return false;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(DbBlock, ByteOffset, BitOffset);
    }
}
