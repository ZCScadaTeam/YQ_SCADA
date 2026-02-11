using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 码垛地址解析器
/// 固定使用4位格式：3位字节 + 1位位
/// DB块号在配置中单独指定
/// 格式: {字节偏移3位}{位偏移1位}
/// 示例: 0001 + DB3 → DB3.0.1
///       0011 + DB3 → DB3.1.1
/// </summary>
public class PalletizerAddressParser : IAddressParser
{
    private readonly int _dbBlock;

    public string Name => "Palletizer";
    public string Description => $"码垛格式（4位：3位字节+1位位，DB块={_dbBlock}）";

    private static readonly Regex AddressRegex = new Regex(
        @"^(\d{4})$",
        RegexOptions.Compiled
    );

    private const int MinDbBlock = 1;
    private const int MaxDbBlock = 999;
    private const int MinByteOffset = 0;
    private const int MaxByteOffset = 999;
    private const int MinBitOffset = 0;
    private const int MaxBitOffset = 7;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="dbBlock">DB块号（从配置中传入）</param>
    public PalletizerAddressParser(int dbBlock)
    {
        if (dbBlock < MinDbBlock || dbBlock > MaxDbBlock)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dbBlock),
                $"DB块号必须在 {MinDbBlock}-{MaxDbBlock} 范围内，实际值: {dbBlock}"
            );
        }

        _dbBlock = dbBlock;
    }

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
                $"地址格式无效: '{customAddress}'. 期望格式: XXXX (4位数字，例如: 0001, 0011)"
            );
        }

        string numberPart = match.Groups[1].Value;

        // 码垛格式: 3位字节偏移 + 1位位偏移
        int byteOffset = int.Parse(numberPart.Substring(0, 3));
        int bitOffset = int.Parse(numberPart.Substring(3, 1));

        ValidateRange(customAddress, byteOffset, bitOffset);

        return new SiemensAddress
        {
            DbBlock = _dbBlock,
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

    private void ValidateRange(string customAddress, int byteOffset, int bitOffset)
    {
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
