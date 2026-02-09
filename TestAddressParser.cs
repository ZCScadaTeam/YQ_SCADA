using DiskSort.DataCollection.Infrastructure;

namespace DiskSort.Tests;

/// <summary>
/// AddressParser 测试程序
/// 独立运行以验证地址解析器功能
/// </summary>
class TestAddressParser
{
    static void Main(string[] args)
    {
        Console.WriteLine("开始运行 AddressParser 测试...\n");
        
        // 运行所有测试
        AddressParserTests.RunAllTests();
        
        Console.WriteLine("\n按任意键退出...");
        Console.ReadKey();
    }
}
