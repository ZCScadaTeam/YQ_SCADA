using DiskSort.DataCollection.Models;

namespace DiskSort.DataCollection.Infrastructure;

/// <summary>
/// 地址解析器接口
/// 定义地址解析的标准契约，支持多种地址格式的扩展
/// </summary>
public interface IAddressParser
{
    /// <summary>
    /// 解析器名称（用于配置中引用）
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 解析器描述
    /// </summary>
    string Description { get; }

    /// <summary>
    /// 解析自定义格式地址到西门子地址
    /// </summary>
    /// <param name="customAddress">自定义格式地址</param>
    /// <returns>解析后的西门子地址对象</returns>
    SiemensAddress Parse(string customAddress);

    /// <summary>
    /// 验证地址格式是否有效
    /// </summary>
    /// <param name="customAddress">自定义格式地址</param>
    /// <returns>如果格式有效返回true，否则返回false</returns>
    bool Validate(string customAddress);

    /// <summary>
    /// 尝试解析地址，不抛出异常
    /// </summary>
    /// <param name="customAddress">自定义格式地址</param>
    /// <param name="result">解析结果</param>
    /// <returns>如果解析成功返回true，否则返回false</returns>
    bool TryParse(string customAddress, out SiemensAddress? result);
}
