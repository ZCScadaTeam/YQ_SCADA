using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 批量读取优化器
/// 将多个报警地址按DB块分组，计算最优字节范围，实现批量读取优化
/// </summary>
public class BatchReadOptimizer
{
    /// <summary>
    /// 批量读取请求
    /// </summary>
    public class BatchReadRequest
    {
        /// <summary>
        /// DB块号
        /// </summary>
        public int DbBlock { get; set; }

        /// <summary>
        /// 起始字节偏移
        /// </summary>
        public int StartByte { get; set; }

        /// <summary>
        /// 读取字节数
        /// </summary>
        public int ByteCount { get; set; }

        /// <summary>
        /// 该批次包含的报警定义列表
        /// </summary>
        public List<AlarmDefinition> Alarms { get; set; } = new();

        /// <summary>
        /// 完整读取地址 (例如: "DB19.0")
        /// </summary>
        public string ReadAddress => $"DB{DbBlock}.{StartByte}";

        public override string ToString()
        {
            return $"DB{DbBlock}: 字节{StartByte}-{StartByte + ByteCount - 1} ({Alarms.Count}个报警)";
        }
    }

    /// <summary>
    /// 将报警地址按DB块分组并计算最优读取范围
    /// </summary>
    /// <param name="alarms">报警定义列表</param>
    /// <returns>批量读取请求列表</returns>
    public static List<BatchReadRequest> GroupByDbBlock(List<AlarmDefinition> alarms)
    {
        if (alarms == null || alarms.Count == 0)
        {
            return new List<BatchReadRequest>();
        }

        // 过滤出有效的报警定义（必须有解析后的地址）
        var validAlarms = alarms
            .Where(a => a.ParsedAddress != null)
            .ToList();

        if (validAlarms.Count == 0)
        {
            return new List<BatchReadRequest>();
        }

        // 按DB块分组
        var groupedByDb = validAlarms
            .GroupBy(a => a.ParsedAddress!.DbBlock)
            .OrderBy(g => g.Key);

        var batchRequests = new List<BatchReadRequest>();

        foreach (var dbGroup in groupedByDb)
        {
            var dbBlock = dbGroup.Key;
            var alarmsInDb = dbGroup.ToList();

            // 计算该DB块的字节范围
            var minByte = alarmsInDb.Min(a => a.ParsedAddress!.ByteOffset);
            var maxByte = alarmsInDb.Max(a => a.ParsedAddress!.ByteOffset);

            // 字节数 = 最大字节 - 最小字节 + 1
            // 因为我们需要读取包含最大字节的完整字节
            var byteCount = maxByte - minByte + 1;

            batchRequests.Add(new BatchReadRequest
            {
                DbBlock = dbBlock,
                StartByte = minByte,
                ByteCount = byteCount,
                Alarms = alarmsInDb
            });
        }

        return batchRequests;
    }

    /// <summary>
    /// 从字节数组中提取指定地址的位状态
    /// </summary>
    /// <param name="data">从PLC读取的字节数组</param>
    /// <param name="startByte">读取的起始字节偏移</param>
    /// <param name="address">要提取的西门子地址</param>
    /// <returns>该地址位的布尔状态</returns>
    public static bool ExtractBitFromBytes(byte[] data, int startByte, SiemensAddress address)
    {
        if (data == null || data.Length == 0)
        {
            throw new ArgumentNullException(nameof(data), "字节数组不能为空");
        }

        if (address == null)
        {
            throw new ArgumentNullException(nameof(address), "地址不能为空");
        }

        // 计算目标字节在数组中的索引
        var byteIndex = address.ByteOffset - startByte;

        // 验证索引范围
        if (byteIndex < 0 || byteIndex >= data.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(address),
                $"地址 {address.FullAddress} 的字节偏移 {address.ByteOffset} 超出数据范围 " +
                $"(起始字节: {startByte}, 数据长度: {data.Length})"
            );
        }

        // 提取指定位
        var targetByte = data[byteIndex];
        var bitValue = (targetByte >> address.BitOffset) & 1;

        return bitValue == 1;
    }

    /// <summary>
    /// 批量从字节数组中提取多个地址的位状态
    /// </summary>
    /// <param name="data">从PLC读取的字节数组</param>
    /// <param name="startByte">读取的起始字节偏移</param>
    /// <param name="alarms">报警定义列表</param>
    /// <returns>地址到状态的映射字典</returns>
    public static Dictionary<string, bool> ExtractAlarmStates(
        byte[] data,
        int startByte,
        List<AlarmDefinition> alarms)
    {
        if (data == null || data.Length == 0)
        {
            throw new ArgumentNullException(nameof(data), "字节数组不能为空");
        }

        if (alarms == null)
        {
            throw new ArgumentNullException(nameof(alarms), "报警列表不能为空");
        }

        var result = new Dictionary<string, bool>();

        foreach (var alarm in alarms)
        {
            if (alarm.ParsedAddress == null)
            {
                continue;
            }

            try
            {
                var state = ExtractBitFromBytes(data, startByte, alarm.ParsedAddress);
                result[alarm.CustomAddress] = state;
            }
            catch (Exception ex)
            {
                // 记录错误但继续处理其他地址
                Console.WriteLine($"提取报警状态失败: {alarm.CustomAddress}, 错误: {ex.Message}");
            }
        }

        return result;
    }
}
