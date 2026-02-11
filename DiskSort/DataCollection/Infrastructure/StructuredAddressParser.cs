using System.Text.RegularExpressions;
using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 结构化地址解析器
/// 解析报警组结构化地址：报警组[n].Alarm[m]
/// 根据配置的DB块和起始地址自动计算实际物理地址
/// </summary>
public class StructuredAddressParser : IAddressParser
{
    public string Name => "Structured";
    public string Description => "结构化格式（报警组[n].Alarm[m]）";

    private static readonly Regex StructuredRegex = new Regex(
        @"(?:.*\.)?报警组\[(\d+)\]\.Alarm\[(\d+)\]",
        RegexOptions.Compiled
    );

    private readonly int _dbBlock;
    private readonly int _startByteOffset;
    private const int AlarmGroupSize = 4; // 每个报警组占4字节（2字节状态 + 2字节报警位）
    private const int AlarmArrayOffset = 2; // 报警数组在组内的偏移（跳过2字节状态）

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="dbBlock">DB块号</param>
    /// <param name="startByteOffset">第一个报警组的起始字节偏移</param>
    public StructuredAddressParser(int dbBlock, int startByteOffset)
    {
        _dbBlock = dbBlock;
        _startByteOffset = startByteOffset;
    }

    public SiemensAddress Parse(string customAddress)
    {
        if (string.IsNullOrWhiteSpace(customAddress))
        {
            throw new ArgumentNullException(nameof(customAddress), "地址不能为空");
        }

        var match = StructuredRegex.Match(customAddress.Trim());
        if (!match.Success)
        {
            throw new FormatException(
                $"地址格式无效: '{customAddress}'. 期望格式: 报警组[n].Alarm[m]"
            );
        }

        int groupIndex = int.Parse(match.Groups[1].Value);
        int alarmIndex = int.Parse(match.Groups[2].Value);

        // 验证索引范围
        if (groupIndex < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customAddress),
                $"报警组索引必须 >= 1，实际值: {groupIndex}"
            );
        }

        if (alarmIndex < 0 || alarmIndex > 15)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customAddress),
                $"报警索引必须在 0-15 范围内，实际值: {alarmIndex}"
            );
        }

        // 计算实际物理地址
        // 报警组[1]起始地址 = _startByteOffset
        // 报警组[n]起始地址 = _startByteOffset + (n-1) * AlarmGroupSize
        // 报警数组起始 = 报警组起始 + AlarmArrayOffset
        // Alarm[m]地址 = 报警数组起始 + m/8, 位偏移 = m%8

        int groupStartByte = _startByteOffset + (groupIndex - 1) * AlarmGroupSize;
        int alarmArrayStartByte = groupStartByte + AlarmArrayOffset;
        int byteOffset = alarmArrayStartByte + alarmIndex / 8;
        int bitOffset = alarmIndex % 8;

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
}
