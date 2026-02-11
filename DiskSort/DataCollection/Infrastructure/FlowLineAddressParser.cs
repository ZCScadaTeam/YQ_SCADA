using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 流水线地址解析器
/// 固定使用6位格式：1位DB + 4位字节 + 1位位
/// 格式: DBnBit-{DB块号1位}{字节偏移4位}{位偏移1位}
/// 示例: DBnBit-247661 → DB2.4766.1
/// </summary>
public class FlowLineAddressParser : IAddressParser
{
    public string Name => "FlowLine";
    public string Description => "流水线格式（6位：1位DB+4位字节+1位位）";

    private static readonly Regex AddressRegex = new Regex(
        @"^DBnBit-(\d+)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    private const int MinDbBlock = 1;
    private const int MaxDbBlock = 999;
    private const int MinByteOffset = 0;
    private const int MaxByteOffset = 65535;
    private const int MinBitOffset = 0;
    private const int MaxBitOffset = 7;

    public SiemensAddress Parse(string customAddress)
    {
        if (string.IsNullOrWhiteSpace(customAddress))
        {
            throw new ArgumentNullException(nameof(customAddress), "地址不能为空");
        }

        var match = AddressRegex.Match(customAddress.Trim());
        if (!match.Success)
        {
            throw new FormatException(
                $"地址格式无效: '{customAddress}'. 期望格式: DBnBit-数字串"
            );
        }

        string numberPart = match.Groups[1].Value;
        
        if (numberPart.Length < 6)
        {
            throw new FormatException(
                $"地址格式无效: '{customAddress}'. 流水线格式数字部分必须是6位"
            );
        }

        // 流水线格式: 1位DB + 4位字节 + 1位位
        int bitOffset = int.Parse(numberPart.Substring(numberPart.Length - 1, 1));
        int byteOffset = int.Parse(numberPart.Substring(numberPart.Length - 5, 4));
        int dbBlock = int.Parse(numberPart.Substring(0, numberPart.Length - 5));

        ValidateRange(customAddress, dbBlock, byteOffset, bitOffset);

        return new SiemensAddress
        {
            DbBlock = dbBlock,
            ByteOffset = byteOffset,
            BitOffset = bitOffset,
            OriginalAddress = customAddress
        };
    }

    public bool Validate(string customAddress)
    {
        if (string.IsNullOrWhiteSpace(customAddress))
        {
            return false;
        }

        try
        {
            Parse(customAddress);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool TryParse(string customAddress, out SiemensAddress? result)
    {
        result = null;
        try
        {
            result = Parse(customAddress);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void ValidateRange(string customAddress, int dbBlock, int byteOffset, int bitOffset)
    {
        if (dbBlock < MinDbBlock || dbBlock > MaxDbBlock)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customAddress),
                $"DB块号必须在 {MinDbBlock}-{MaxDbBlock} 范围内，实际值: {dbBlock}"
            );
        }

        if (byteOffset < MinByteOffset || byteOffset > MaxByteOffset)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customAddress),
                $"字节偏移必须在 {MinByteOffset}-{MaxByteOffset} 范围内，实际值: {byteOffset}"
            );
        }

        if (bitOffset < MinBitOffset || bitOffset > MaxBitOffset)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customAddress),
                $"位偏移必须在 {MinBitOffset}-{MaxBitOffset} 范围内，实际值: {bitOffset}"
            );
        }
    }
}
