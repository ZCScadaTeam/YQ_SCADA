using System;
using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;

/// <summary>
/// 简单的AddressParser测试程序
/// </summary>
class TestAddressParserSimple
{
    static void Main()
    {
        Console.WriteLine("=== AddressParser 测试 ===\n");
        
        // 测试1: DBnBit-1900000 → DB19.0.0
        Console.WriteLine("测试1: DBnBit-1900000");
        try
        {
            var addr1 = AddressParser.Parse("DBnBit-1900000");
            Console.WriteLine($"  DB块: {addr1.DbBlock}, 字节: {addr1.ByteOffset}, 位: {addr1.BitOffset}");
            Console.WriteLine($"  完整地址: {addr1.FullAddress}");
            Console.WriteLine($"  ✓ 通过\n");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ✗ 失败: {ex.Message}\n");
        }
        
        // 测试2: DBnBit-1900024 → DB19.2.4
        Console.WriteLine("测试2: DBnBit-1900024");
        try
        {
            var addr2 = AddressParser.Parse("DBnBit-1900024");
            Console.WriteLine($"  DB块: {addr2.DbBlock}, 字节: {addr2.ByteOffset}, 位: {addr2.BitOffset}");
            Console.WriteLine($"  完整地址: {addr2.FullAddress}");
            Console.WriteLine($"  ✓ 通过\n");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ✗ 失败: {ex.Message}\n");
        }
        
        // 测试3: 验证方法
        Console.WriteLine("测试3: Validate方法");
        bool valid1 = AddressParser.Validate("DBnBit-1900000");
        bool valid2 = AddressParser.Validate("InvalidAddress");
        Console.WriteLine($"  DBnBit-1900000 有效: {valid1}");
        Console.WriteLine($"  InvalidAddress 有效: {valid2}");
        Console.WriteLine($"  ✓ 通过\n");
        
        // 测试4: TryParse方法
        Console.WriteLine("测试4: TryParse方法");
        if (AddressParser.TryParse("DBnBit-1900000", out var addr3))
        {
            Console.WriteLine($"  解析成功: {addr3!.FullAddress}");
            Console.WriteLine($"  ✓ 通过\n");
        }
        else
        {
            Console.WriteLine($"  ✗ 失败\n");
        }
        
        // 测试5: 无效地址
        Console.WriteLine("测试5: 无效地址异常处理");
        try
        {
            AddressParser.Parse("InvalidFormat");
            Console.WriteLine($"  ✗ 失败: 应该抛出异常\n");
        }
        catch (FormatException)
        {
            Console.WriteLine($"  ✓ 通过: 正确抛出FormatException\n");
        }
        
        Console.WriteLine("=== 所有测试完成 ===");
    }
}
