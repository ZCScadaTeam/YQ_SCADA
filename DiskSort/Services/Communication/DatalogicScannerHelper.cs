using INET.Tools;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;

namespace DiskSortMachine.APP.Services.Communication;

/// <summary>
/// 德利捷扫码器TCP通信助手
/// 优化版本，支持异步操作和更好的错误处理
/// </summary>
public class DatalogicScannerHelper : IDisposable
{
    private TcpClient? _tcpClient;
    private NetworkStream? _networkStream;
    private readonly string _ipAddress;
    private readonly int _port;
    private readonly AppLogger? _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private readonly SemaphoreSlim _scanLock = new(1, 1);
    private string _lastReceivedData = string.Empty;
    private bool _isReceiving = false;
    private CancellationTokenSource? _receiveCts;
    
    /// <summary>
    /// 是否已连接
    /// </summary>
    public bool IsConnected => _tcpClient?.Connected ?? false;
    
    /// <summary>
    /// 连接状态变化事件
    /// </summary>
    public event EventHandler<bool>? ConnectionStateChanged;
    
    /// <summary>
    /// 数据接收事件
    /// </summary>
    public event EventHandler<string>? DataReceived;
    
    public DatalogicScannerHelper(string ipAddress, int port, AppLogger? logger = null)
    {
        _ipAddress = ipAddress;
        _port = port;
        _logger = logger;
    }
    
    /// <summary>
    /// 打开连接
    /// </summary>
    public async Task<bool> OpenAsync(CancellationToken ct = default)
    {
        await _connectionLock.WaitAsync(ct);
        
        try
        {
            // 如果已连接，直接返回
            if (IsConnected)
            {
                _logger?.Debug("扫码器已连接");
                return true;
            }
            
            // 清理旧连接
            await CloseInternalAsync();
            
            // 创建新连接
            _tcpClient = new TcpClient();
            
            _logger?.Info($"正在连接扫码器: {_ipAddress}:{_port}");
            
            // 设置超时
            var connectTask = _tcpClient.ConnectAsync(_ipAddress, _port);
            var timeoutTask = Task.Delay(5000, ct);
            var completedTask = await Task.WhenAny(connectTask, timeoutTask);
            
            if (completedTask == timeoutTask)
            {
                _logger?.Error("扫码器连接超时");
                await CloseInternalAsync();
                return false;
            }
            
            if (!_tcpClient.Connected)
            {
                _logger?.Error("扫码器连接失败");
                return false;
            }
            
            _networkStream = _tcpClient.GetStream();
            
            // 启动接收线程
            StartReceiving();
            
            _logger?.Info("扫码器连接成功");
            ConnectionStateChanged?.Invoke(this, true);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger?.Error(ex, "扫码器连接异常");
            await CloseInternalAsync();
            return false;
        }
        finally
        {
            _connectionLock.Release();
        }
    }
    
    /// <summary>
    /// 关闭连接
    /// </summary>
    public async Task CloseAsync()
    {
        await _connectionLock.WaitAsync();
        
        try
        {
            await CloseInternalAsync();
            ConnectionStateChanged?.Invoke(this, false);
        }
        finally
        {
            _connectionLock.Release();
        }
    }
    
    /// <summary>
    /// 内部关闭方法（不加锁）
    /// </summary>
    private async Task CloseInternalAsync()
    {
        // 停止接收
        _isReceiving = false;
        _receiveCts?.Cancel();
        _receiveCts?.Dispose();
        _receiveCts = null;
        
        // 关闭流
        if (_networkStream != null)
        {
            await _networkStream.DisposeAsync();
            _networkStream = null;
        }
        
        // 关闭客户端
        _tcpClient?.Close();
        _tcpClient?.Dispose();
        _tcpClient = null;
        
        _logger?.Debug("扫码器连接已关闭");
    }
    
    /// <summary>
    /// 启动接收线程
    /// </summary>
    private void StartReceiving()
    {
        _isReceiving = true;
        _receiveCts = new CancellationTokenSource();
        
        _ = Task.Run(async () =>
        {
            var buffer = new byte[1024];
            
            while (_isReceiving && !_receiveCts.Token.IsCancellationRequested)
            {
                try
                {
                    if (_networkStream == null || !_networkStream.CanRead)
                    {
                        break;
                    }
                    
                    var bytesRead = await _networkStream.ReadAsync(buffer, _receiveCts.Token);
                    
                    if (bytesRead > 0)
                    {
                        var data = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                        data = data.Replace("\r\n", "").Replace("\r", "").Replace("\n", "").Trim();
                        
                        if (!string.IsNullOrEmpty(data))
                        {
                            // 清理第一个字符（如果是非打印字符）
                            // 德利捷扫码器可能在数据前添加控制字符
                            if (data.Length > 0)
                            {
                                var firstChar = data[0];
                                
                                // 检查第一个字符是否是非打印字符（ASCII < 32 或 > 126）
                                if (firstChar < 32 || firstChar > 126)
                                {
                                    var cleanedData = data.Substring(1);
                                    _logger?.Debug($"扫码数据清理: 原始长度={data.Length}, 首字节=[{(int)firstChar}], 清理后=\"{cleanedData}\"");
                                    data = cleanedData;
                                }
                            }
                            
                            if (!string.IsNullOrEmpty(data))
                            {
                                _lastReceivedData = data;
                                _logger?.Debug($"接收到扫码数据: {data}");
                                DataReceived?.Invoke(this, data);
                            }
                        }
                    }
                    else
                    {
                        // 连接已断开
                        _logger?.Warn("扫码器连接已断开");
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger?.Error(ex, "接收数据异常");
                    break;
                }
            }
            
            _isReceiving = false;
            
            // 通知连接断开
            if (_tcpClient?.Connected == false)
            {
                ConnectionStateChanged?.Invoke(this, false);
            }
        }, _receiveCts.Token);
    }
    
    /// <summary>
    /// 发送命令
    /// </summary>
    private async Task<bool> SendCommandAsync(string command, CancellationToken ct = default)
    {
        try
        {
            if (_networkStream == null || !_networkStream.CanWrite)
            {
                _logger?.Error("网络流不可写");
                return false;
            }
            
            var data = Encoding.ASCII.GetBytes(command);
            await _networkStream.WriteAsync(data, ct);
            await _networkStream.FlushAsync(ct);
            
            _logger?.Debug($"发送命令: {command}");
            return true;
        }
        catch (Exception ex)
        {
            _logger?.Error(ex, $"发送命令失败: {command}");
            return false;
        }
    }
    
    /// <summary>
    /// 触发扫码
    /// </summary>
    public async Task<string> TriggerAsync(int timeoutMs = 5000, CancellationToken ct = default)
    {
        // 防止并发扫码
        if (!await _scanLock.WaitAsync(0, ct))
        {
            _logger?.Warn("已有扫码操作进行中");
            return "NG";
        }
        
        try
        {
            // 确保连接
            if (!IsConnected)
            {
                _logger?.Warn("扫码器未连接，尝试重连");
                if (!await OpenAsync(ct))
                {
                    return "NG";
                }
            }
            
            // 清空上次数据
            _lastReceivedData = string.Empty;
            
            // 发送开始命令
            if (!await SendCommandAsync("start", ct))
            {
                return "NG";
            }
            
            // 等待数据或超时
            var stopwatch = Stopwatch.StartNew();
            
            while (stopwatch.ElapsedMilliseconds < timeoutMs)
            {
                if (ct.IsCancellationRequested)
                {
                    await SendCommandAsync("stop", ct);
                    return "NG";
                }
                
                if (!string.IsNullOrEmpty(_lastReceivedData))
                {
                    var result = _lastReceivedData;
                    _logger?.Info($"扫码成功: {result}");
                    return result;
                }
                
                await Task.Delay(100, ct);
            }
            
            // 超时，发送停止命令
            await SendCommandAsync("stop", ct);
            
            _logger?.Warn($"扫码超时 ({timeoutMs}ms)");
            return "NG";
        }
        catch (OperationCanceledException)
        {
            _logger?.Warn("扫码操作已取消");
            await SendCommandAsync("stop", CancellationToken.None);
            return "NG";
        }
        catch (Exception ex)
        {
            _logger?.Error(ex, "扫码异常");
            return "NG";
        }
        finally
        {
            _scanLock.Release();
        }
    }
    
    /// <summary>
    /// 带重试的扫码
    /// </summary>
    public async Task<string> TriggerWithRetryAsync(
        int retryCount = 3, 
        int timeoutMs = 5000, 
        int retryDelayMs = 500,
        CancellationToken ct = default)
    {
        for (int i = 0; i < retryCount; i++)
        {
            if (i > 0)
            {
                _logger?.Info($"第{i + 1}次重试扫码");
                await Task.Delay(retryDelayMs, ct);
            }
            
            var result = await TriggerAsync(timeoutMs, ct);
            
            if (!result.Contains("NG", StringComparison.OrdinalIgnoreCase))
            {
                return result;
            }
        }
        
        _logger?.Error($"扫码失败，已重试{retryCount}次");
        return "NG";
    }
    
    /// <summary>
    /// 获取连接信息
    /// </summary>
    public string GetConnectionInfo()
    {
        return $"扫码器->{_ipAddress}:{_port} [{(IsConnected ? "已连接" : "未连接")}]";
    }
    
    public void Dispose()
    {
        CloseAsync().Wait();
        _connectionLock.Dispose();
        _scanLock.Dispose();
    }
}
