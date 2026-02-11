using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 收包机地址解析器
/// 固定使用5-6位格式：1位DB + 3位字节 + 1位位
/// 格式: DBnBit-{DB块号1位}{字节偏移3位}{位偏移1位}
/// 示例: DBnBit-303170 → DB3.317.0
///       DBnBit-31250 → DB3.125.0
/// </summary>
public class PackageMachineAddressParser : IAddressParser
{
    public string Name => "PackageMachine";
    public string Description => "收包机格式（5-6位：1位DB+3位字节+1位位）";

    private static readonly Regex AddressRegex = new Regex(
        @"^DBnBit-(\d{5,6})$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    private const int MinDbBlock = 1;
    private const int MaxDbBlock = 9;
    private const int MinByteOffset = 0;
    private const int MaxByteOffset = 999;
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
                $"地址格式无效: '{customAddress}'. 期望格式: DBnBit-XXXXX 或 DBnBit-XXXXXX (5-6位数字，例如: DBnBit-303170)"
            );
        }

        string numberPart = match.Groups[1].Value;
        
        // 收包机格式: 1位DB块号 + 3位字节偏移 + 1位位偏移
        int dbBlock = int.Parse(numberPart.Substring(0, 1));
        int byteOffset = int.Parse(numberPart.Substring(1, numberPart.Length - 2));
        int bitOffset = int.Parse(numberPart.Substring(numberPart.Length - 1, 1));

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
