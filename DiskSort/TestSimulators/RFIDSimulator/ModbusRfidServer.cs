using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace RFIDSimulator
{
    /// <summary>
    /// Modbus TCP RFID服务器
    /// 模拟RFID设备，维护寄存器数组并响应客户端读写请求
    /// </summary>
    public class ModbusRfidServer
    {
        private readonly int _port;
        private readonly ushort[] _registers;
        private TcpListener? _listener;
        private bool _running;

        public ModbusRfidServer(int port = 10502)
        {
            _port = port;
            _registers = new ushort[200]; // 200个寄存器 = 400字节
        }

        /// <summary>
        /// 初始化所有工位数据
        /// </summary>
        public void InitializeStationData()
        {
            Console.WriteLine("正在初始化工位数据...");
            
            // 工位一（寄存器1，字节偏移2）
            SetStationData(1, gear: 5, qty: 100, deviceId: "DEV001");
            
            // 工位二（寄存器21，字节偏移42）
            SetStationData(21, gear: 8, qty: 150, deviceId: "DEV002");
            
            // 工位三位置1（寄存器71，字节偏移142）
            SetStationData(71, gear: 3, qty: 80, deviceId: "DEV003-P1");
            
            // 工位三位置2（寄存器51，字节偏移102）
            SetStationData(51, gear: 6, qty: 90, deviceId: "DEV003-P2");
            
            // 工位三位置3（寄存器31，字节偏移62）
            SetStationData(31, gear: 9, qty: 110, deviceId: "DEV003-P3");
            
            // 工位三位置4（寄存器11，字节偏移22）
            SetStationData(11, gear: 12, qty: 120, deviceId: "DEV003-P4");
            
            Console.WriteLine("✓ 所有工位数据初始化完成\n");
        }

        /// <summary>
        /// 设置工位数据
        /// </summary>
        /// <param name="regAddr">寄存器起始地址</param>
        /// <param name="gear">挡位号</param>
        /// <param name="qty">数量</param>
        /// <param name="deviceId">设备ID（最多10字符）</param>
        public void SetStationData(int regAddr, byte gear, byte qty, string deviceId)
        {
            // 寄存器0: 挡位号(高字节) + 数量(低字节)
            _registers[regAddr] = (ushort)((gear << 8) | qty);
            
            // 寄存器1-3: 保留（全0）
            _registers[regAddr + 1] = 0;
            _registers[regAddr + 2] = 0;
            _registers[regAddr + 3] = 0;
            
            // 寄存器4-8: 设备ID（10字节 = 5个寄存器）
            var deviceBytes = Encoding.ASCII.GetBytes(deviceId.PadRight(10, '\0'));
            for (int i = 0; i < 5; i++)
            {
                ushort high = deviceBytes[i * 2];
                ushort low = deviceBytes[i * 2 + 1];
                _registers[regAddr + 4 + i] = (ushort)((high << 8) | low);
            }
            
            Console.WriteLine($"  寄存器{regAddr}: 挡位={gear}, 数量={qty}, ID={deviceId}");
        }

        /// <summary>
        /// 启动服务器
        /// </summary>
        public void Start()
        {
            _running = true;
            _listener = new TcpListener(IPAddress.Parse("127.0.0.1"), _port);
            _listener.Start();
            
            Console.WriteLine($"✓ Modbus RFID服务器启动在端口 {_port}");
            Console.WriteLine("等待客户端连接...\n");
            
            while (_running)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    Console.WriteLine($"客户端连接: {client.Client.RemoteEndPoint}");
                    
                    var thread = new Thread(() => HandleClient(client));
                    thread.IsBackground = true;
                    thread.Start();
                }
                catch (Exception ex)
                {
                    if (_running)
                    {
                        Console.WriteLine($"接受连接错误: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 停止服务器
        /// </summary>
        public void Stop()
        {
            _running = false;
            _listener?.Stop();
            Console.WriteLine("服务器已停止");
        }

        /// <summary>
        /// 处理客户端连接
        /// </summary>
        private void HandleClient(TcpClient client)
        {
            try
            {
                using var stream = client.GetStream();
                var buffer = new byte[1024];
                
                while (_running && client.Connected)
                {
                    var bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;
                    
                    var request = new byte[bytesRead];
                    Array.Copy(buffer, request, bytesRead);
                    
                    var response = ProcessRequest(request);
                    if (response != null)
                    {
                        stream.Write(response, 0, response.Length);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理客户端错误: {ex.Message}");
            }
            finally
            {
                client.Close();
                Console.WriteLine("客户端断开连接");
            }
        }

        /// <summary>
        /// 处理Modbus请求
        /// </summary>
        private byte[]? ProcessRequest(byte[] request)
        {
            if (request.Length < 8) return null;
            
            var transId = new byte[] { request[0], request[1] };
            var protoId = new byte[] { request[2], request[3] };
            var unitId = request[6];
            var funcCode = request[7];
            
            if (funcCode == 0x03) // 读保持寄存器
            {
                return HandleReadRegisters(request, transId, protoId, unitId);
            }
            else if (funcCode == 0x10) // 写多个寄存器
            {
                return HandleWriteRegisters(request, transId, protoId, unitId);
            }
            
            return null;
        }

        /// <summary>
        /// 处理读寄存器请求（功能码0x03）
        /// </summary>
        private byte[] HandleReadRegisters(byte[] request, byte[] transId, byte[] protoId, byte unitId)
        {
            var startAddr = (ushort)((request[8] << 8) | request[9]);
            var regCount = (ushort)((request[10] << 8) | request[11]);
            
            Console.WriteLine($"  读取: 寄存器{startAddr}, 数量{regCount}");
            
            // 读取寄存器数据
            var byteCount = (byte)(regCount * 2);
            var data = new byte[byteCount];
            
            for (int i = 0; i < regCount; i++)
            {
                var reg = _registers[startAddr + i];
                data[i * 2] = (byte)((reg >> 8) & 0xFF);
                data[i * 2 + 1] = (byte)(reg & 0xFF);
            }
            
            // 构造响应
            var response = new byte[9 + byteCount];
            response[0] = transId[0];
            response[1] = transId[1];
            response[2] = protoId[0];
            response[3] = protoId[1];
            response[4] = 0;
            response[5] = (byte)(3 + byteCount);
            response[6] = unitId;
            response[7] = 0x03;
            response[8] = byteCount;
            Array.Copy(data, 0, response, 9, byteCount);
            
            return response;
        }

        /// <summary>
        /// 处理写寄存器请求（功能码0x10）
        /// </summary>
        private byte[] HandleWriteRegisters(byte[] request, byte[] transId, byte[] protoId, byte unitId)
        {
            var startAddr = (ushort)((request[8] << 8) | request[9]);
            var regCount = (ushort)((request[10] << 8) | request[11]);
            var byteCount = request[12];
            
            Console.WriteLine($"  写入: 寄存器{startAddr}, 数量{regCount}");
            
            // 写入寄存器
            for (int i = 0; i < regCount; i++)
            {
                var offset = 13 + i * 2;
                _registers[startAddr + i] = (ushort)((request[offset] << 8) | request[offset + 1]);
            }
            
            // 构造响应
            var response = new byte[12];
            response[0] = transId[0];
            response[1] = transId[1];
            response[2] = protoId[0];
            response[3] = protoId[1];
            response[4] = 0;
            response[5] = 6;
            response[6] = unitId;
            response[7] = 0x10;
            response[8] = request[8];
            response[9] = request[9];
            response[10] = request[10];
            response[11] = request[11];
            
            return response;
        }

        /// <summary>
        /// 显示当前寄存器数据
        /// </summary>
        public void DisplayRegisters(int startAddr, int count)
        {
            Console.WriteLine($"\n寄存器 {startAddr} - {startAddr + count - 1}:");
            for (int i = 0; i < count; i++)
            {
                var reg = _registers[startAddr + i];
                Console.WriteLine($"  寄存器{startAddr + i}: 0x{reg:X4} ({reg})");
            }
            Console.WriteLine();
        }
    }

    /// <summary>
    /// 程序入口
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Modbus RFID 模拟服务器 ===\n");
            
            // 解析端口参数
            int port = 10502;
            if (args.Length > 0 && int.TryParse(args[0], out var p))
            {
                port = p;
            }
            
            var server = new ModbusRfidServer(port);
            
            // 初始化工位数据
            server.InitializeStationData();
            
            // 启动服务器（在后台线程）
            var serverThread = new Thread(() => server.Start());
            serverThread.IsBackground = true;
            serverThread.Start();
            
            // 命令行交互
            Console.WriteLine("命令:");
            Console.WriteLine("  set <寄存器地址> <挡位号> <数量> <设备ID> - 设置工位数据");
            Console.WriteLine("  show <寄存器地址> <数量> - 显示寄存器数据");
            Console.WriteLine("  quit - 退出\n");
            
            while (true)
            {
                Console.Write("> ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input)) continue;
                
                var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                
                var cmd = parts[0].ToLower();
                
                if (cmd == "quit" || cmd == "exit")
                {
                    server.Stop();
                    break;
                }
                else if (cmd == "set" && parts.Length >= 5)
                {
                    if (int.TryParse(parts[1], out var addr) &&
                        byte.TryParse(parts[2], out var gear) &&
                        byte.TryParse(parts[3], out var qty))
                    {
                        var deviceId = parts[4];
                        server.SetStationData(addr, gear, qty, deviceId);
                        Console.WriteLine("✓ 数据已更新");
                    }
                    else
                    {
                        Console.WriteLine("✗ 参数格式错误");
                    }
                }
                else if (cmd == "show" && parts.Length >= 3)
                {
                    if (int.TryParse(parts[1], out var addr) &&
                        int.TryParse(parts[2], out var count))
                    {
                        server.DisplayRegisters(addr, count);
                    }
                    else
                    {
                        Console.WriteLine("✗ 参数格式错误");
                    }
                }
                else
                {
                    Console.WriteLine("✗ 未知命令");
                }
            }
        }
    }
}
