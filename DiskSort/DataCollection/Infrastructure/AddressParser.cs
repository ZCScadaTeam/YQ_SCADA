using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 地址解析器
/// 将自定义地址格式 (DBnBit-XXYYZZ) 转换为西门子PLC标准格式 (DB.XX.YY.Z)
/// </summary>
public static class AddressParser
{
    // 地址格式正则表达式: DBnBit-XXYYZZ
    // XX: DB块号 (1-999, 可以是1-3位数字)
    // YY: 字节偏移 (0-65535, 可以是1-5位数字)
    // ZZ: 位偏移 (0-7, 1位数字)
    private static readonly Regex AddressRegex = new Regex(
        @"^DBnBit-(\d{1,3})(\d{5})(\d)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    // 验证范围常量
    private const int MinDbBlock = 1;
    private const int MaxDbBlock = 999;
    private const int MinByteOffset = 0;
    private const int MaxByteOffset = 65535;
    private const int MinBitOffset = 0;
    private const int MaxBitOffset = 7;

    /// <summary>
    /// 解析自定义格式地址到西门子地址
    /// </summary>
    /// <param name="customAddress">自定义格式地址 (例如: "DBnBit-1900000")</param>
    /// <returns>解析后的西门子地址对象</returns>
    /// <exception cref="ArgumentNullException">地址为空时抛出</exception>
    /// <exception cref="FormatException">地址格式无效时抛出</exception>
    /// <exception cref="ArgumentOutOfRangeException">地址值超出范围时抛出</exception>
    public static SiemensAddress Parse(string customAddress)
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
                $"期望格式: DBnBit-XXYYZZ (例如: DBnBit-1900000)"
            );
        }

        // 提取各部分
        int dbBlock = int.Parse(match.Groups[1].Value);
        int byteOffset = int.Parse(match.Groups[2].Value);
        int bitOffset = int.Parse(match.Groups[3].Value);

        // 验证范围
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

        return new SiemensAddress
        {
            DbBlock = dbBlock,
            ByteOffset = byteOffset,
            BitOffset = bitOffset,
            OriginalAddress = customAddress
        };
    }

    /// <summary>
    /// 批量解析地址
    /// </summary>
    /// <param name="customAddresses">自定义格式地址列表</param>
    /// <returns>解析后的西门子地址列表</returns>
    public static List<SiemensAddress> ParseBatch(IEnumerable<string> customAddresses)
    {
        if (customAddresses == null)
        {
            throw new ArgumentNullException(nameof(customAddresses));
        }

        var results = new List<SiemensAddress>();
        foreach (var address in customAddresses)
        {
            try
            {
                results.Add(Parse(address));
            }
            catch (Exception ex)
            {
                // 记录错误但继续处理其他地址
                // 在实际使用中，这里应该使用日志记录
                Console.WriteLine($"解析地址失败: {address}, 错误: {ex.Message}");
            }
        }

        return results;
    }

    /// <summary>
    /// 验证地址格式是否有效
    /// </summary>
    /// <param name="customAddress">自定义格式地址</param>
    /// <returns>如果格式有效返回true，否则返回false</returns>
    public static bool Validate(string customAddress)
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

    /// <summary>
    /// 尝试解析地址，不抛出异常
    /// </summary>
    /// <param name="customAddress">自定义格式地址</param>
    /// <param name="result">解析结果</param>
    /// <returns>如果解析成功返回true，否则返回false</returns>
    public static bool TryParse(string customAddress, out SiemensAddress? result)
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
}
