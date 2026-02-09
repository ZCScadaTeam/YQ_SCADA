namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 测试运行器
/// 用于运行数据采集平台的单元测试
/// </summary>
public static class TestRunner
{
    /// <summary>
    /// 运行所有测试
    /// </summary>
    public static void RunAllTests()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("数据采集平台 - 单元测试");
        Console.WriteLine("========================================\n");

        // 运行 AddressParser 测试
        AddressParserTests.RunAllTests();

        Console.WriteLine("\n========================================");
        Console.WriteLine("所有测试完成");
        Console.WriteLine("========================================");
    }
}
