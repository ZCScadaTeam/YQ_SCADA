using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// AddressParser 单元测试
/// 验证地址解析器的正确性
/// </summary>
public static class AddressParserTests
{
    /// <summary>
    /// 运行所有测试
    /// </summary>
    public static void RunAllTests()
    {
        Console.WriteLine("=== AddressParser 单元测试 ===\n");

        int passed = 0;
        int failed = 0;

        // 测试有效地址解析
        RunTest("测试 DBnBit-1900000 解析", TestParse_ValidAddress_1900000, ref passed, ref failed);
        RunTest("测试 DBnBit-1900024 解析", TestParse_ValidAddress_1900024, ref passed, ref failed);
        RunTest("测试 DBnBit-1900007 解析", TestParse_ValidAddress_1900007, ref passed, ref failed);
        RunTest("测试 DBnBit-9996553507 解析", TestParse_ValidAddress_MaxValues, ref passed, ref failed);

        // 测试边界值
        RunTest("测试最小DB块 (DB1)", TestParse_MinDbBlock, ref passed, ref failed);
        RunTest("测试最大DB块 (DB999)", TestParse_MaxDbBlock, ref passed, ref failed);
        RunTest("测试最大字节偏移 (65535)", TestParse_MaxByteOffset, ref passed, ref failed);
        RunTest("测试最大位偏移 (7)", TestParse_MaxBitOffset, ref passed, ref failed);

        // 测试无效地址
        RunTest("测试空地址", TestParse_NullAddress, ref passed, ref failed);
        RunTest("测试空白地址", TestParse_WhitespaceAddress, ref passed, ref failed);
        RunTest("测试格式错误", TestParse_InvalidFormat, ref passed, ref failed);
        RunTest("测试DB块超出范围 (0)", TestParse_DbBlockTooSmall, ref passed, ref failed);
        RunTest("测试DB块超出范围 (1000)", TestParse_DbBlockTooLarge, ref passed, ref failed);
        RunTest("测试字节偏移超出范围", TestParse_ByteOffsetTooLarge, ref passed, ref failed);
        RunTest("测试位偏移超出范围", TestParse_BitOffsetTooLarge, ref passed, ref failed);

        // 测试验证方法
        RunTest("测试 Validate 有效地址", TestValidate_ValidAddress, ref passed, ref failed);
        RunTest("测试 Validate 无效地址", TestValidate_InvalidAddress, ref passed, ref failed);

        // 测试 TryParse 方法
        RunTest("测试 TryParse 有效地址", TestTryParse_ValidAddress, ref passed, ref failed);
        RunTest("测试 TryParse 无效地址", TestTryParse_InvalidAddress, ref passed, ref failed);

        // 测试批量解析
        RunTest("测试批量解析", TestParseBatch, ref passed, ref failed);

        Console.WriteLine($"\n=== 测试完成 ===");
        Console.WriteLine($"通过: {passed}");
        Console.WriteLine($"失败: {failed}");
        Console.WriteLine($"总计: {passed + failed}");
    }

    private static void RunTest(string testName, Action testAction, ref int passed, ref int failed)
    {
        try
        {
            testAction();
            Console.WriteLine($"✓ {testName}");
            passed++;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ {testName}");
            Console.WriteLine($"  错误: {ex.Message}");
            failed++;
        }
    }

    // === 有效地址解析测试 ===

    private static void TestParse_ValidAddress_1900000()
    {
        var result = AddressParser.Parse("DBnBit-1900000");
        AssertEqual(19, result.DbBlock, "DB块");
        AssertEqual(0, result.ByteOffset, "字节偏移");
        AssertEqual(0, result.BitOffset, "位偏移");
        AssertEqual("DB19.0.0", result.FullAddress, "完整地址");
    }

    private static void TestParse_ValidAddress_1900024()
    {
        var result = AddressParser.Parse("DBnBit-1900024");
        AssertEqual(19, result.DbBlock, "DB块");
        AssertEqual(2, result.ByteOffset, "字节偏移");
        AssertEqual(4, result.BitOffset, "位偏移");
        AssertEqual("DB19.2.4", result.FullAddress, "完整地址");
    }

    private static void TestParse_ValidAddress_1900007()
    {
        var result = AddressParser.Parse("DBnBit-1900007");
        AssertEqual(19, result.DbBlock, "DB块");
        AssertEqual(0, result.ByteOffset, "字节偏移");
        AssertEqual(7, result.BitOffset, "位偏移");
        AssertEqual("DB19.0.7", result.FullAddress, "完整地址");
    }

    private static void TestParse_ValidAddress_MaxValues()
    {
        var result = AddressParser.Parse("DBnBit-9996553507");
        AssertEqual(999, result.DbBlock, "DB块");
        AssertEqual(65535, result.ByteOffset, "字节偏移");
        AssertEqual(7, result.BitOffset, "位偏移");
        AssertEqual("DB999.65535.7", result.FullAddress, "完整地址");
    }

    // === 边界值测试 ===

    private static void TestParse_MinDbBlock()
    {
        var result = AddressParser.Parse("DBnBit-100000");
        AssertEqual(1, result.DbBlock, "最小DB块");
    }

    private static void TestParse_MaxDbBlock()
    {
        var result = AddressParser.Parse("DBnBit-99900000");
        AssertEqual(999, result.DbBlock, "最大DB块");
    }

    private static void TestParse_MaxByteOffset()
    {
        var result = AddressParser.Parse("DBnBit-1655350");
        AssertEqual(1, result.DbBlock, "DB块");
        AssertEqual(65535, result.ByteOffset, "最大字节偏移");
    }

    private static void TestParse_MaxBitOffset()
    {
        var result = AddressParser.Parse("DBnBit-1000007");
        AssertEqual(1, result.DbBlock, "DB块");
        AssertEqual(0, result.ByteOffset, "字节偏移");
        AssertEqual(7, result.BitOffset, "最大位偏移");
    }

    // === 无效地址测试 ===

    private static void TestParse_NullAddress()
    {
        AssertThrows<ArgumentNullException>(() => AddressParser.Parse(null!));
    }

    private static void TestParse_WhitespaceAddress()
    {
        AssertThrows<ArgumentNullException>(() => AddressParser.Parse("   "));
    }

    private static void TestParse_InvalidFormat()
    {
        AssertThrows<FormatException>(() => AddressParser.Parse("InvalidFormat"));
    }

    private static void TestParse_DbBlockTooSmall()
    {
        AssertThrows<ArgumentOutOfRangeException>(() => AddressParser.Parse("DBnBit-000000"));
    }

    private static void TestParse_DbBlockTooLarge()
    {
        AssertThrows<ArgumentOutOfRangeException>(() => AddressParser.Parse("DBnBit-100000000"));
    }

    private static void TestParse_ByteOffsetTooLarge()
    {
        AssertThrows<ArgumentOutOfRangeException>(() => AddressParser.Parse("DBnBit-1999990"));
    }

    private static void TestParse_BitOffsetTooLarge()
    {
        AssertThrows<ArgumentOutOfRangeException>(() => AddressParser.Parse("DBnBit-1000008"));
    }

    // === Validate 方法测试 ===

    private static void TestValidate_ValidAddress()
    {
        var result = AddressParser.Validate("DBnBit-1900000");
        AssertTrue(result, "有效地址应该返回 true");
    }

    private static void TestValidate_InvalidAddress()
    {
        var result = AddressParser.Validate("InvalidAddress");
        AssertFalse(result, "无效地址应该返回 false");
    }

    // === TryParse 方法测试 ===

    private static void TestTryParse_ValidAddress()
    {
        var success = AddressParser.TryParse("DBnBit-1900000", out var result);
        AssertTrue(success, "TryParse 应该成功");
        AssertNotNull(result, "结果不应该为 null");
        AssertEqual(19, result!.DbBlock, "DB块");
    }

    private static void TestTryParse_InvalidAddress()
    {
        var success = AddressParser.TryParse("InvalidAddress", out var result);
        AssertFalse(success, "TryParse 应该失败");
        AssertNull(result, "结果应该为 null");
    }

    // === 批量解析测试 ===

    private static void TestParseBatch()
    {
        var addresses = new List<string>
        {
            "DBnBit-1900000",
            "DBnBit-1900024",
            "InvalidAddress", // 这个会被跳过
            "DBnBit-2000000"
        };

        var results = AddressParser.ParseBatch(addresses);
        AssertEqual(3, results.Count, "应该解析3个有效地址");
        AssertEqual(19, results[0].DbBlock, "第一个地址的DB块");
        AssertEqual(19, results[1].DbBlock, "第二个地址的DB块");
        AssertEqual(20, results[2].DbBlock, "第三个地址的DB块");
    }

    // === 断言辅助方法 ===

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new Exception($"{message}: 期望 {expected}, 实际 {actual}");
        }
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition)
        {
            throw new Exception($"{message}: 期望 true, 实际 false");
        }
    }

    private static void AssertFalse(bool condition, string message)
    {
        if (condition)
        {
            throw new Exception($"{message}: 期望 false, 实际 true");
        }
    }

    private static void AssertNotNull<T>(T? value, string message) where T : class
    {
        if (value == null)
        {
            throw new Exception($"{message}: 值不应该为 null");
        }
    }

    private static void AssertNull<T>(T? value, string message) where T : class
    {
        if (value != null)
        {
            throw new Exception($"{message}: 值应该为 null");
        }
    }

    private static void AssertThrows<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
            throw new Exception($"期望抛出 {typeof(TException).Name} 异常，但没有抛出");
        }
        catch (TException)
        {
            // 预期的异常
        }
        catch (Exception ex)
        {
            throw new Exception($"期望抛出 {typeof(TException).Name} 异常，但抛出了 {ex.GetType().Name}");
        }
    }
}
