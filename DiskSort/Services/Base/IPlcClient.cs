using HslCommunication;
using HslCommunication.Core;

namespace DiskSortMachine.APP.Services.Base;

/// <summary>
/// PLC客户端接口
/// 统一HSL库中各种PLC类型的接口
/// </summary>
public interface IPlcClient : IDisposable
{
    /// <summary>
    /// IP地址
    /// </summary>
    string IpAddress { get; set; }
    
    /// <summary>
    /// 端口
    /// </summary>
    int Port { get; set; }
    
    /// <summary>
    /// 是否已连接
    /// </summary>
    bool IsConnected { get; set; }
    
    /*
    /// <summary>
    /// 数据格式
    /// </summary>
    DataFormat DataFormat { get; set; }*/
    
    /// <summary>
    /// 接收超时时间（毫秒）
    /// </summary>
    int ReceiveTimeOut { get; set; }
    
    /// <summary>
    /// 连接服务器
    /// </summary>
    OperateResult ConnectServer();
    
    /// <summary>
    /// 关闭连接
    /// </summary>
    OperateResult ConnectClose();
    
    /// <summary>
    /// 读取字节数组
    /// </summary>
    OperateResult<byte[]> Read(string address, ushort length);
    
    /// <summary>
    /// 异步读取字节数组
    /// </summary>
    Task<OperateResult<byte[]>> ReadAsync(string address, ushort length);
    
    /// <summary>
    /// 读取Int16
    /// </summary>
    OperateResult<short> ReadInt16(string address);
    
    /// <summary>
    /// 异步读取Int16
    /// </summary>
    Task<OperateResult<short>> ReadInt16Async(string address);
    
    /// <summary>
    /// 读取Int32
    /// </summary>
    OperateResult<int> ReadInt32(string address);
    
    /// <summary>
    /// 异步读取Int32
    /// </summary>
    Task<OperateResult<int>> ReadInt32Async(string address);
    
    /// <summary>
    /// 读取字符串
    /// </summary>
    OperateResult<string> ReadString(string address, ushort length = 0);
    
    /// <summary>
    /// 异步读取字符串
    /// </summary>
    Task<OperateResult<string>> ReadStringAsync(string address, ushort length = 0);
    
    /// <summary>
    /// 读取布尔数组
    /// </summary>
    OperateResult<bool[]> ReadBool(string address, ushort length);
    
    /// <summary>
    /// 读取布尔数组
    /// </summary>
    OperateResult<bool> ReadBool(string address);
    
    /// <summary>
    /// 写入数据
    /// </summary>
    OperateResult Write(string address, byte[] value);
    
    /// <summary>
    /// 写入Int16
    /// </summary>
    OperateResult Write(string address, short value);
    
    /// <summary>
    /// 异步写入Int16
    /// </summary>
    Task<OperateResult> WriteAsync(string address, short value);
    
    /// <summary>
    /// 写入Int32
    /// </summary>
    OperateResult Write(string address, int value);
    
    /// <summary>
    /// 异步写入Int32
    /// </summary>
    Task<OperateResult> WriteAsync(string address, int value);
    
    /// <summary>
    /// 写入字符串
    /// </summary>
    OperateResult Write(string address, string value);
    
    /// <summary>
    /// 异步写入字符串
    /// </summary>
    Task<OperateResult> WriteAsync(string address, string value);
    
    /// <summary>
    /// 写入Float
    /// </summary>
    OperateResult Write(string address, float value);
    
    /// <summary>
    /// 异步写入Float
    /// </summary>
    Task<OperateResult> WriteAsync(string address, float value);
    
    /// <summary>
    /// 写入Float数组
    /// </summary>
    OperateResult Write(string address, float[] value);
    
    /// <summary>
    /// 异步写入Float数组
    /// </summary>
    Task<OperateResult> WriteAsync(string address, float[] value);
    
    /// <summary>
    /// 写入UInt16数组
    /// </summary>
    OperateResult Write(string address, ushort[] value);
    
    /// <summary>
    /// 异步写入UInt16数组
    /// </summary>
    Task<OperateResult> WriteAsync(string address, ushort[] value);
}
