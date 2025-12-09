using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ScannerSimulator;

/// <summary>
/// 扫码器模拟器 - 模拟德利捷扫码器TCP通信
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        var port = 10104;
        var simulator = new ScannerSimulator();
        
        Console.WriteLine("========================================");
        Console.WriteLine("  扫码器模拟器");
        Console.WriteLine("========================================");
        Console.WriteLine();
        
        await simulator.Start(port);
    }
}

public class ScannerSimulator
{
    private TcpListener? _listener;
    private bool _running;
    private readonly List<TcpClient> _clients = new();
    private readonly object _clientsLock = new();
    
    public async Task Start(int port = 10104)
    {
        try
        {
            _listener = new TcpListener(IPAddress.Parse("127.0.0.1"), port);
            _listener.Start();
            _running = true;
            
            Console.WriteLine($"✓ 扫码器模拟器已启动");
            Console.WriteLine($"  监听地址: 127.0.0.1:{port}");
            Console.WriteLine();
            Console.WriteLine("使用说明:");
            Console.WriteLine("  - 输入条码并按回车发送给所有连接的客户端");
            Console.WriteLine("  - 输入 'quit' 或 'exit' 退出");
            Console.WriteLine("  - 输入 'clients' 查看连接的客户端");
            Console.WriteLine("  - 输入 'test' 发送测试条码");
            Console.WriteLine();
            
            // 接受客户端连接
            _ = Task.Run(() => AcceptClientsAsync());
            
            // 控制台输入模拟扫码
            await HandleConsoleInputAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ 启动失败: {ex.Message}");
        }
    }
    
    private async Task AcceptClientsAsync()
    {
        while (_running)
        {
            try
            {
                var client = await _listener!.AcceptTcpClientAsync();
                
                lock (_clientsLock)
                {
                    _clients.Add(client);
                }
                
                var endpoint = client.Client.RemoteEndPoint;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ✓ 客户端已连接: {endpoint}");
                Console.Write("> ");
                
                // 监听客户端断开
                _ = Task.Run(() => MonitorClientAsync(client));
            }
            catch (Exception ex) when (_running)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ✗ 接受连接失败: {ex.Message}");
            }
        }
    }
    
    private async Task MonitorClientAsync(TcpClient client)
    {
        try
        {
            var stream = client.GetStream();
            var buffer = new byte[1024];
            
            while (_running && client.Connected)
            {
                var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) break;
                
                // 可以处理客户端发来的命令
                var data = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ← 收到数据: {data.Trim()}");
                Console.Write("> ");
            }
        }
        catch { }
        finally
        {
            var endpoint = client.Client.RemoteEndPoint;
            lock (_clientsLock)
            {
                _clients.Remove(client);
            }
            client.Close();
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ✗ 客户端已断开: {endpoint}");
            Console.Write("> ");
        }
    }
    
    private async Task HandleConsoleInputAsync()
    {
        while (_running)
        {
            Console.Write("> ");
            var input = Console.ReadLine();
            
            if (string.IsNullOrEmpty(input))
                continue;
            
            switch (input.ToLower())
            {
                case "quit":
                case "exit":
                    _running = false;
                    break;
                    
                case "clients":
                    ShowClients();
                    break;
                    
                case "test":
                    await SendBarcodeAsync("TEST123456789");
                    break;
                    
                case "help":
                case "?":
                    ShowHelp();
                    break;
                    
                default:
                    await SendBarcodeAsync(input);
                    break;
            }
        }
        
        Stop();
    }
    
    private async Task SendBarcodeAsync(string barcode)
    {
        if (_clients.Count == 0)
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ⚠ 没有连接的客户端");
            return;
        }
        
        // 模拟扫码器数据格式：条码 + 回车换行
        var data = Encoding.ASCII.GetBytes(barcode + "\r\n");
        var successCount = 0;
        
        lock (_clientsLock)
        {
            foreach (var client in _clients.ToList())
            {
                try
                {
                    if (client.Connected)
                    {
                        var stream = client.GetStream();
                        stream.Write(data, 0, data.Length);
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ✗ 发送失败: {ex.Message}");
                    _clients.Remove(client);
                }
            }
        }
        
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] → 已发送条码: {barcode} (发送给 {successCount} 个客户端)");
    }
    
    private void ShowClients()
    {
        lock (_clientsLock)
        {
            Console.WriteLine($"当前连接的客户端数量: {_clients.Count}");
            for (int i = 0; i < _clients.Count; i++)
            {
                var client = _clients[i];
                Console.WriteLine($"  [{i + 1}] {client.Client.RemoteEndPoint}");
            }
        }
    }
    
    private void ShowHelp()
    {
        Console.WriteLine();
        Console.WriteLine("可用命令:");
        Console.WriteLine("  <条码>    - 发送条码给所有客户端");
        Console.WriteLine("  test      - 发送测试条码 TEST123456789");
        Console.WriteLine("  clients   - 显示连接的客户端");
        Console.WriteLine("  help, ?   - 显示此帮助");
        Console.WriteLine("  quit, exit - 退出程序");
        Console.WriteLine();
    }
    
    public void Stop()
    {
        _running = false;
        
        lock (_clientsLock)
        {
            foreach (var client in _clients)
            {
                try { client.Close(); } catch { }
            }
            _clients.Clear();
        }
        
        try { _listener?.Stop(); } catch { }
        
        Console.WriteLine();
        Console.WriteLine("扫码器模拟器已停止");
    }
}
