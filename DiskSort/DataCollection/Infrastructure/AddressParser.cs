using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 地址解析器
/// 将自定义地址格式转换为西门子PLC标准格式
/// 
/// 支持两种格式:
/// 1. 立库格式(5位字节偏移): DBnBit-{数字串}
///    从右往左解析: 最后1位=位偏移, 倒数2-5位(4位)=字节偏移, 其余=DB块号
///    示例: DBnBit-1900000 → DB19, 字节0, 位0
///          DBnBit-1900107 → DB19, 字节10, 位7
/// 
/// 2. 流水线格式(6位字节偏移): DBnBit-{数字串}
///    从右往左解析: 最后1位=位偏移, 倒数2-6位(5位)=字节偏移, 其余=DB块号
///    示例: DBnBit-247661 → DB2, 字节4766, 位1
///          DBnBit-251780 → DB2, 字节5178, 位0
/// 
/// 自动识别规则:
/// - 如果数字串长度 <= 7位, 使用6位字节偏移格式(流水线)
/// - 如果数字串长度 > 7位, 使用4位字节偏移格式(立库)
/// </summary>
public static class AddressParser
{
    // 地址格式正则表达式: DBnBit-数字串
    private static readonly Regex AddressRegex = new Regex(
        @"^DBnBit-(\d+)$",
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
    /// 自动识别立库格式(4位字节偏移)或流水线格式(5位字节偏移)
    /// 
    /// 立库格式: DBnBit-1900000 → DB19, 字节0, 位0
    /// 流水线格式: DBnBit-247661 → DB2, 字节4766, 位1
    /// </summary>
    /// <param name="customAddress">自定义格式地址</param>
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
                $"期望格式: DBnBit-数字串 (例如: DBnBit-1900000 或 DBnBit-247661)"
            );
        }

        // 提取数字部分
        string numberPart = match.Groups[1].Value;
        
        // 数字串至少需要5位 (DB块号至少1位 + 字节偏移至少4位 + 位偏移1位)
        if (numberPart.Length < 5)
        {
            throw new FormatException(
                $"地址格式无效: '{customAddress}'. " +
                $"数字部分至少需要5位"
            );
        }

        int dbBlock, byteOffset, bitOffset;

        // 自动识别格式:
        // - 数字串长度 <= 7位: 使用6位字节偏移格式(流水线) - DB块号1-2位 + 字节偏移5位 + 位偏移1位
        // - 数字串长度 > 7位: 使用5位字节偏移格式(立库) - DB块号多位 + 字节偏移4位 + 位偏移1位
        if (numberPart.Length <= 7)
        {
            // 流水线格式: 6位字节偏移
            // 从右往左: 最后1位=位偏移, 倒数2-6位(5位)=字节偏移, 其余=DB块号
            bitOffset = int.Parse(numberPart.Substring(numberPart.Length - 1, 1));
            byteOffset = int.Parse(numberPart.Substring(numberPart.Length - 6, 5));
            dbBlock = int.Parse(numberPart.Substring(0, numberPart.Length - 6));
        }
        else
        {
            // 立库格式: 5位字节偏移
            // 从右往左: 最后1位=位偏移, 倒数2-5位(4位)=字节偏移, 其余=DB块号
            bitOffset = int.Parse(numberPart.Substring(numberPart.Length - 1, 1));
            byteOffset = int.Parse(numberPart.Substring(numberPart.Length - 5, 4));
            dbBlock = int.Parse(numberPart.Substring(0, numberPart.Length - 5));
        }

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
