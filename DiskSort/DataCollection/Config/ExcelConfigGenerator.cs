using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace DiskSort.DataCollection.Config;

/// <summary>
/// Excel报警配置文件生成器
/// 用于将CSV或数据转换为标准格式的Excel配置文件
/// </summary>
public class ExcelConfigGenerator
{
    /// <summary>
    /// 从CSV文件生成Excel配置文件
    /// </summary>
    /// <param name="csvFilePath">CSV文件路径</param>
    /// <param name="excelFilePath">输出Excel文件路径</param>
    public static void GenerateFromCsv(string csvFilePath, string excelFilePath)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("报警配置");

        // 读取CSV文件
        var lines = File.ReadAllLines(csvFilePath);
        if (lines.Length == 0)
        {
            throw new InvalidOperationException("CSV文件为空");
        }

        // 写入数据
        for (int i = 0; i < lines.Length; i++)
        {
            var values = lines[i].Split(',');
            for (int j = 0; j < values.Length; j++)
            {
                worksheet.Cells[i + 1, j + 1].Value = values[j];
            }
        }

        // 格式化表头
        FormatHeader(worksheet, lines[0].Split(',').Length);

        // 自动调整列宽
        worksheet.Cells.AutoFitColumns();

        // 保存文件
        var fileInfo = new FileInfo(excelFilePath);
        package.SaveAs(fileInfo);
    }

    /// <summary>
    /// 创建标准格式的报警配置Excel文件
    /// </summary>
    /// <param name="excelFilePath">输出Excel文件路径</param>
    /// <param name="plcName">PLC名称</param>
    public static void CreateStandardTemplate(string excelFilePath, string plcName = "立库1")
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("报警配置");

        // 设置表头
        worksheet.Cells[1, 1].Value = "地址";
        worksheet.Cells[1, 2].Value = "描述";
        worksheet.Cells[1, 3].Value = "级别";
        worksheet.Cells[1, 4].Value = "类别";
        worksheet.Cells[1, 5].Value = "代码";

        // 添加示例数据
        var sampleData = new[]
        {
            new { Address = "DBnBit-1900000", Description = "电机1故障", Level = 1, Category = "机械故障", Code = "ALM001" },
            new { Address = "DBnBit-1900001", Description = "传感器1异常", Level = 2, Category = "传感器故障", Code = "ALM002" },
            new { Address = "DBnBit-1900002", Description = "温度过高", Level = 1, Category = "温度异常", Code = "ALM003" },
            new { Address = "DBnBit-1900003", Description = "压力异常", Level = 2, Category = "压力异常", Code = "ALM004" },
            new { Address = "DBnBit-1900004", Description = "液位低", Level = 2, Category = "液位异常", Code = "ALM005" }
        };

        for (int i = 0; i < sampleData.Length; i++)
        {
            var row = i + 2;
            worksheet.Cells[row, 1].Value = sampleData[i].Address;
            worksheet.Cells[row, 2].Value = sampleData[i].Description;
            worksheet.Cells[row, 3].Value = sampleData[i].Level;
            worksheet.Cells[row, 4].Value = sampleData[i].Category;
            worksheet.Cells[row, 5].Value = sampleData[i].Code;
        }

        // 格式化表头
        FormatHeader(worksheet, 5);

        // 自动调整列宽
        worksheet.Cells.AutoFitColumns();

        // 添加说明工作表
        AddInstructionSheet(package);

        // 保存文件
        var fileInfo = new FileInfo(excelFilePath);
        package.SaveAs(fileInfo);
    }

    /// <summary>
    /// 格式化表头
    /// </summary>
    private static void FormatHeader(ExcelWorksheet worksheet, int columnCount)
    {
        using var headerRange = worksheet.Cells[1, 1, 1, columnCount];
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        headerRange.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
        headerRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        headerRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);
    }

    /// <summary>
    /// 添加说明工作表
    /// </summary>
    private static void AddInstructionSheet(ExcelPackage package)
    {
        var sheet = package.Workbook.Worksheets.Add("使用说明");

        sheet.Cells[1, 1].Value = "报警配置Excel文件使用说明";
        sheet.Cells[1, 1].Style.Font.Bold = true;
        sheet.Cells[1, 1].Style.Font.Size = 14;

        var instructions = new[]
        {
            "",
            "必需列：",
            "  - 地址：PLC报警地址，格式为 DBnBit-XXYYZZ",
            "    例如：DBnBit-1900000 表示 DB19.0.0",
            "    XX: DB块号 (1-999)",
            "    YY: 字节偏移 (0-65535，5位数字)",
            "    ZZ: 位偏移 (0-7，1位数字)",
            "",
            "  - 描述：报警描述信息",
            "",
            "可选列：",
            "  - 级别：报警级别 (1=严重, 2=警告, 3=提示)，默认为2",
            "  - 类别：报警类别，如机械故障、传感器故障等",
            "  - 代码：报警代码，用于MES系统识别",
            "",
            "注意事项：",
            "  1. 表头名称可以灵活变化，系统会自动识别包含关键字的列",
            "  2. 地址不能重复",
            "  3. 描述不能为空",
            "  4. 文件保存在 Assets/AlarmConfigs/ 目录下",
            "  5. 支持热重载，修改后系统会自动检测并重新加载"
        };

        for (int i = 0; i < instructions.Length; i++)
        {
            sheet.Cells[i + 2, 1].Value = instructions[i];
        }

        sheet.Column(1).Width = 80;
    }

    /// <summary>
    /// 批量生成多个PLC的配置文件
    /// </summary>
    /// <param name="outputDirectory">输出目录</param>
    /// <param name="plcNames">PLC名称列表</param>
    public static void GenerateMultiplePlcConfigs(string outputDirectory, params string[] plcNames)
    {
        Directory.CreateDirectory(outputDirectory);

        foreach (var plcName in plcNames)
        {
            var filePath = Path.Combine(outputDirectory, $"{plcName}报警配置.xlsx");
            CreateStandardTemplate(filePath, plcName);
        }
    }
}
