namespace DiskSort.DataCollection.Config;

/// <summary>
/// Excel配置文件生成程序
/// 运行此类的Main方法来生成标准格式的Excel配置文件
/// </summary>
public class GenerateExcelConfigs
{
    public static void Main(string[] args)
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var configDir = Path.Combine(baseDir, "Assets", "AlarmConfigs");
            
            Console.WriteLine("开始生成Excel配置文件...");
            Console.WriteLine($"输出目录: {configDir}");
            
            // 方式1: 从CSV模板生成Excel
            var csvPath = Path.Combine(configDir, "报警配置模板.csv");
            if (File.Exists(csvPath))
            {
                var excelPath = Path.Combine(configDir, "立库1报警配置.xlsx");
                ExcelConfigGenerator.GenerateFromCsv(csvPath, excelPath);
                Console.WriteLine($"✓ 已生成: {excelPath}");
            }
            
            // 方式2: 批量生成多个PLC的配置文件
            var plcNames = new[]
            {
                "立库1", "立库2", "立库3", "立库4", "立库5",
                "立库6", "立库7", "立库8", "立库9", "立库10"
            };
            
            ExcelConfigGenerator.GenerateMultiplePlcConfigs(configDir, plcNames);
            Console.WriteLine($"✓ 已生成 {plcNames.Length} 个PLC配置文件");
            
            Console.WriteLine("\n所有配置文件生成完成！");
            Console.WriteLine("文件位置: " + configDir);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"生成失败: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }
}
