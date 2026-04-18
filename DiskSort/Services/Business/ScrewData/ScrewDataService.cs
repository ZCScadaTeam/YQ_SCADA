using System.IO;
using System.Linq;
using DiskSortMachine.APP.Config;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.ScrewData;

/// <summary>
/// 螺丝枪CSV数据读取服务
/// </summary>
public class ScrewDataService
{
    private readonly AutoPackageAppConfig _appConfig;
    private readonly AppLogger _logger;

    public ScrewDataService(
        AutoPackageAppConfig appConfig,
        [Inject(Name = "@ScrewData")] AppLogger logger)
    {
        _appConfig = appConfig;
        _logger = logger;
    }

    public ScrewDataDto? ReadOp10LeftLastResult() => ReadLastLine(GetRequiredPath(_appConfig.ScrewData.Op10LeftCsvPath), "工位1-左枪");

    public ScrewDataDto? ReadOp10RightLastResult() => ReadLastLine(GetRequiredPath(_appConfig.ScrewData.Op10RightCsvPath), "工位1-右枪");

    public ScrewDataDto? ReadOp20LastResult() => ReadLastLine(GetRequiredPath(_appConfig.ScrewData.Op20CsvPath), "工位2");

    /// <summary>从今日 CSV 读取末尾若干条有效数据（用于校验或补读）</summary>
    public IReadOnlyList<ScrewDataDto> ReadLastLines(string csvDirectory, string sourceTag, int count)
    {
        if (count <= 0)
        {
            return Array.Empty<ScrewDataDto>();
        }

        var fileName = $"{DateTime.Now:yyyy-MM-dd}.csv";
        var filePath = Path.Combine(csvDirectory, fileName);

        if (!File.Exists(filePath))
        {
            _logger.Warn($"{sourceTag} 今日螺丝数据文件不存在: {filePath}");
            return Array.Empty<ScrewDataDto>();
        }

        try
        {
            var lines = File.ReadAllLines(filePath);
            var dataLines = lines.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();

            if (dataLines.Length == 0)
            {
                _logger.Warn($"{sourceTag} 螺丝数据文件无有效数据: {filePath}");
                return Array.Empty<ScrewDataDto>();
            }

            var take = Math.Min(count, dataLines.Length);
            var segment = dataLines[^take..];
            var list = new List<ScrewDataDto>(take);
            foreach (var line in segment)
            {
                var dto = TryParseDataLine(line, sourceTag);
                if (dto != null)
                {
                    list.Add(dto);
                }
            }

            return list;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"{sourceTag} 批量读取螺丝数据文件异常: {filePath}");
            return Array.Empty<ScrewDataDto>();
        }
    }

    public ScrewDataDto? ReadLastLine(string csvDirectory, string sourceTag)
    {
        var fileName = $"{DateTime.Now:yyyy-MM-dd}.csv";
        var filePath = Path.Combine(csvDirectory, fileName);

        if (!File.Exists(filePath))
        {
            _logger.Warn($"{sourceTag} 今日螺丝数据文件不存在: {filePath}");
            return null;
        }

        try
        {
            var lines = File.ReadAllLines(filePath);
            var dataLines = lines.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();

            if (dataLines.Length == 0)
            {
                _logger.Warn($"{sourceTag} 螺丝数据文件无有效数据: {filePath}");
                return null;
            }

            var lastLine = dataLines.Last();
            return TryParseDataLine(lastLine, sourceTag);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"{sourceTag} 读取螺丝数据文件异常: {filePath}");
            return null;
        }
    }

    private ScrewDataDto? TryParseDataLine(string line, string sourceTag)
    {
        var cols = line.Split(',');

        if (cols.Length < 20)
        {
            _logger.Warn($"{sourceTag} 螺丝数据列数不足（期望>=20，实际={cols.Length}）: {line}");
            return null;
        }

        return new ScrewDataDto
        {
            TorqueValue = cols[5].Trim('"'),
            LockAngle = cols[8].Trim('"'),
            CurrentTime = cols[19].Trim('"')
        };
    }

    private static string GetRequiredPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("螺丝CSV路径未配置");
        }

        return path;
    }
}
