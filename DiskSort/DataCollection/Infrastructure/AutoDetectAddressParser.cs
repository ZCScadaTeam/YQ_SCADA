using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 自动检测地址解析器
/// 根据地址长度自动选择立库格式或流水线格式
/// 这是当前默认的解析器，保持向后兼容
/// </summary>
public class AutoDetectAddressParser : IAddressParser
{
    public string Name => "AutoDetect";
    public string Description => "自动检测格式（立库/流水线）";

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
                $"地址格式无效: '{customAddress}'. " +
                $"期望格式: DBnBit-数字串"
            );
        }

        string numberPart = match.Groups[1].Value;
        
        if (numberPart.Length < 5)
        {
            throw new FormatException(
                $"地址格式无效: '{customAddress}'. 数字部分至少需要5位"
            );
        }

        int dbBlock, byteOffset, bitOffset;

        // 自动识别: 6位使用流水线格式(1位DB+4位字节+1位位), 7位使用立库格式(2位DB+4位字节+1位位)
        if (numberPart.Length == 6)
        {
            // 流水线格式: 1位DB + 4位字节 + 1位位
            bitOffset = int.Parse(numberPart.Substring(5, 1));
            byteOffset = int.Parse(numberPart.Substring(1, 4));
            dbBlock = int.Parse(numberPart.Substring(0, 1));
        }
        else if (numberPart.Length == 7)
        {
            // 立库格式: 2位DB + 4位字节 + 1位位
            bitOffset = int.Parse(numberPart.Substring(6, 1));
            byteOffset = int.Parse(numberPart.Substring(2, 4));
            dbBlock = int.Parse(numberPart.Substring(0, 2));
        }
        else
        {
            throw new FormatException(
                $"地址格式无效: '{customAddress}'. 数字部分必须是6位（流水线）或7位（立库）"
            );
        }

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
