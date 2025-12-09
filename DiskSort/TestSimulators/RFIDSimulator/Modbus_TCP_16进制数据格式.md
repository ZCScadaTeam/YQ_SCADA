# Modbus TCP 16进制数据格式手册

## Modbus TCP 协议格式

### MBAP Header (7字节) + PDU (功能码 + 数据)

```
[事务ID][协议ID][长度][单元ID][功能码][数据...]
 2字节   2字节   2字节  1字节   1字节    N字节
```

## 读取保持寄存器 (功能码 0x03)

### 请求格式

```
事务ID    协议ID    长度      单元ID  功能码  起始地址  寄存器数量
00 01    00 00    00 06    01     03     XX XX    YY YY
```

**字段说明**：
- **事务ID** (2字节): 事务标识，可以是任意值，响应时会返回相同值
- **协议ID** (2字节): 固定为 `00 00` (Modbus协议)
- **长度** (2字节): 后续字节数 (单元ID + PDU)，读取请求固定为 `00 06`
- **单元ID** (1字节): 从站地址，通常为 `01`
- **功能码** (1字节): `03` = 读保持寄存器
- **起始地址** (2字节): 寄存器起始地址 (大端序)
- **寄存器数量** (2字节): 要读取的寄存器数量 (大端序)

### 响应格式

```
事务ID    协议ID    长度      单元ID  功能码  字节数  数据...
00 01    00 00    XX XX    01     03     YY     [数据]
```

## 写入多个寄存器 (功能码 0x10)

### 请求格式

```
事务ID    协议ID    长度      单元ID  功能码  起始地址  寄存器数  字节数  数据...
00 01    00 00    XX XX    01     10     YY YY    ZZ ZZ    AA    [数据]
```

## RFID数据示例

### 数据结构 (20字节)

```
偏移  | 字段        | 长度 | 示例值
------|------------|------|--------
+0    | 挡位号      | 1    | 05
+1    | 数量        | 1    | 64 (100)
+2~7  | 保留        | 6    | 00 00 00 00 00 00
+8~17 | 设备ID      | 10   | 44 45 56 30 30 31 00 00 00 00 (DEV001)
```

## 实际示例

### 示例1: 工位一数据 (偏移2, 挡位5, 数量100, 设备ID=DEV001)

#### 步骤1: 准备数据 (20字节)
```
偏移0-1:   05 64                                    (挡位5, 数量100)
偏移2-7:   00 00 00 00 00 00                        (保留)
偏移8-17:  44 45 56 30 30 31 00 00 00 00            (DEV001)
```

完整数据：
```
05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
```

#### 步骤2: 转换为寄存器值 (10个寄存器)

每个寄存器2字节，大端序：
```
寄存器0:  05 64
寄存器1:  00 00
寄存器2:  00 00
寄存器3:  00 00
寄存器4:  44 45  (DE)
寄存器5:  56 30  (V0)
寄存器6:  30 31  (01)
寄存器7:  00 00
寄存器8:  00 00
寄存器9:  00 00
```

#### 步骤3: 构造Modbus TCP写入请求

**写入到偏移2 = 寄存器地址1**

```
事务ID:        00 01
协议ID:        00 00
长度:          00 19 (25字节 = 1+1+2+2+1+20)
单元ID:        01
功能码:        10 (写多个寄存器)
起始地址:      00 01 (寄存器1)
寄存器数量:    00 0A (10个寄存器)
字节数:        14 (20字节)
数据:          05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
```

**完整16进制报文**：
```
00 01 00 00 00 19 01 10 00 01 00 0A 14 05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
```

### 示例2: 工位二数据 (偏移42, 挡位8, 数量150, 设备ID=DEV002)

#### 数据 (20字节)
```
08 96 00 00 00 00 00 00 44 45 56 30 30 32 00 00 00 00
```

#### 写入到偏移42 = 寄存器地址21

**完整16进制报文**：
```
00 01 00 00 00 19 01 10 00 15 00 0A 14 08 96 00 00 00 00 00 00 44 45 56 30 30 32 00 00 00 00
```

### 示例3: 工位三位置1 (偏移142, 挡位3, 数量80, 设备ID=DEV003-P1)

#### 数据 (20字节)
```
03 50 00 00 00 00 00 00 44 45 56 30 30 33 2D 50 31 00
```

#### 写入到偏移142 = 寄存器地址71

**完整16进制报文**：
```
00 01 00 00 00 19 01 10 00 47 00 0A 14 03 50 00 00 00 00 00 00 44 45 56 30 30 33 2D 50 31 00
```

## 读取数据示例

### 读取工位一数据 (从偏移0读取80字节 = 40个寄存器)

**请求报文**：
```
00 01 00 00 00 06 01 03 00 00 00 28
```

**字段解析**：
- `00 01`: 事务ID
- `00 00`: 协议ID
- `00 06`: 长度
- `01`: 单元ID
- `03`: 功能码(读保持寄存器)
- `00 00`: 起始地址(寄存器0)
- `00 28`: 寄存器数量(40个 = 80字节)

**响应报文示例**：
```
00 01 00 00 00 53 01 03 50 [80字节数据]
```

其中偏移2-21的数据就是工位一的RFID数据。

## 使用TCP工具发送

### 使用 netcat (nc)

```bash
# 将16进制转换为二进制并发送
echo "00010000001901100001000A140564000000000000004445563030310000000000" | xxd -r -p | nc 127.0.0.1 10502
```

### 使用 Python

```python
import socket

# 工位一数据
data = bytes.fromhex("00010000001901100001000A140564000000000000004445563030310000000000")

sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
sock.connect(("127.0.0.1", 10502))
sock.send(data)
response = sock.recv(1024)
print("响应:", response.hex())
sock.close()
```

### 使用 PowerShell

```powershell
# 创建TCP客户端
$client = New-Object System.Net.Sockets.TcpClient("127.0.0.1", 10502)
$stream = $client.GetStream()

# 16进制字符串转字节数组
$hexString = "00010000001901100001000A140564000000000000004445563030310000000000"
$bytes = [byte[]]::new($hexString.Length / 2)
for ($i = 0; $i -lt $hexString.Length; $i += 2) {
    $bytes[$i / 2] = [Convert]::ToByte($hexString.Substring($i, 2), 16)
}

# 发送数据
$stream.Write($bytes, 0, $bytes.Length)

# 读取响应
$buffer = New-Object byte[] 1024
$bytesRead = $stream.Read($buffer, 0, $buffer.Length)
$response = [BitConverter]::ToString($buffer[0..($bytesRead-1)]).Replace("-", " ")
Write-Host "响应: $response"

$stream.Close()
$client.Close()
```

## 快速参考表

### 常用工位的寄存器地址

| 工位 | 字节偏移 | 寄存器地址 | 16进制地址 |
|------|---------|-----------|-----------|
| 工位一 | 2 | 1 | 00 01 |
| 工位二 | 42 | 21 | 00 15 |
| 工位三位置1 | 142 | 71 | 00 47 |
| 工位三位置2 | 102 | 51 | 00 33 |
| 工位三位置3 | 62 | 31 | 00 1F |
| 工位三位置4 | 22 | 11 | 00 0B |

### ASCII字符对照表 (常用)

| 字符 | 16进制 | 字符 | 16进制 |
|------|--------|------|--------|
| 0 | 30 | A | 41 |
| 1 | 31 | B | 42 |
| 2 | 32 | C | 43 |
| 3 | 33 | D | 44 |
| 4 | 34 | E | 45 |
| 5 | 35 | F | 46 |
| 6 | 36 | V | 56 |
| 7 | 37 | - | 2D |
| 8 | 38 | P | 50 |
| 9 | 39 | \0 | 00 |

### 数值转换

| 十进制 | 16进制 | 说明 |
|--------|--------|------|
| 1 | 01 | 挡位1 |
| 5 | 05 | 挡位5 |
| 10 | 0A | 挡位10 |
| 21 | 15 | 挡位21 |
| 50 | 32 | 数量50 |
| 100 | 64 | 数量100 |
| 150 | 96 | 数量150 |
| 200 | C8 | 数量200 |

## 完整测试报文集合

### 工位一 (偏移2)
```
挡位5, 数量100, DEV001:
00 01 00 00 00 19 01 10 00 01 00 0A 14 05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
```

### 工位二 (偏移42)
```
挡位8, 数量150, DEV002:
00 01 00 00 00 19 01 10 00 15 00 0A 14 08 96 00 00 00 00 00 00 44 45 56 30 30 32 00 00 00 00
```

### 工位三位置1 (偏移142)
```
挡位3, 数量80, DEV003-P1:
00 01 00 00 00 19 01 10 00 47 00 0A 14 03 50 00 00 00 00 00 00 44 45 56 30 30 33 2D 50 31 00
```

### 工位三位置2 (偏移102)
```
挡位6, 数量90, DEV003-P2:
00 01 00 00 00 19 01 10 00 33 00 0A 14 06 5A 00 00 00 00 00 00 44 45 56 30 30 33 2D 50 32 00
```

### 工位三位置3 (偏移62)
```
挡位9, 数量110, DEV003-P3:
00 01 00 00 00 19 01 10 00 1F 00 0A 14 09 6E 00 00 00 00 00 00 44 45 56 30 30 33 2D 50 33 00
```

### 工位三位置4 (偏移22)
```
挡位12, 数量120, DEV003-P4:
00 01 00 00 00 19 01 10 00 0B 00 0A 14 0C 78 00 00 00 00 00 00 44 45 56 30 30 33 2D 50 34 00
```

## Modbus TCP 服务器响应格式

### 读取保持寄存器响应 (功能码 0x03)

#### 客户端请求（读取80字节）
```
00 01 00 00 00 06 01 03 00 00 00 28
```

#### 服务器响应格式
```
事务ID    协议ID    长度      单元ID  功能码  字节数  数据...
00 01    00 00    00 53    01     03     50     [80字节数据]
```

**字段说明**：
- **事务ID** (2字节): 与请求相同 `00 01`
- **协议ID** (2字节): 固定 `00 00`
- **长度** (2字节): `00 53` (83字节 = 1单元ID + 1功能码 + 1字节数 + 80数据)
- **单元ID** (1字节): `01`
- **功能码** (1字节): `03`
- **字节数** (1字节): `50` (80字节 = 0x50)
- **数据** (80字节): 实际的寄存器数据

#### 完整响应示例（工位一数据在偏移2）

假设寄存器数据：
- 寄存器0-1: `00 00 05 64` (偏移0-3: 前2字节空，偏移2开始是挡位5，数量100)
- 寄存器2-9: 保留和设备ID数据
- 其他寄存器: 全0

```
00 01 00 00 00 53 01 03 50 
00 00 05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
[后续60字节全0]
00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
```

### 写入多个寄存器响应 (功能码 0x10)

#### 客户端请求（写入工位一数据）
```
00 01 00 00 00 19 01 10 00 01 00 0A 14 05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
```

#### 服务器响应格式
```
事务ID    协议ID    长度      单元ID  功能码  起始地址  寄存器数
00 01    00 00    00 06    01     10     00 01    00 0A
```

**字段说明**：
- **事务ID** (2字节): 与请求相同 `00 01`
- **协议ID** (2字节): 固定 `00 00`
- **长度** (2字节): `00 06` (6字节)
- **单元ID** (1字节): `01`
- **功能码** (1字节): `10`
- **起始地址** (2字节): 与请求相同 `00 01`
- **寄存器数量** (2字节): 与请求相同 `00 0A` (10个寄存器)

#### 完整响应示例
```
00 01 00 00 00 06 01 10 00 01 00 0A
```

### 错误响应格式

如果请求有错误，服务器返回异常响应：

```
事务ID    协议ID    长度      单元ID  异常码  异常代码
00 01    00 00    00 03    01     83     XX
```

**异常码** = 功能码 + 0x80
- 读取异常: `83` (0x03 + 0x80)
- 写入异常: `90` (0x10 + 0x80)

**常见异常代码**：
- `01`: 非法功能码
- `02`: 非法数据地址
- `03`: 非法数据值
- `04`: 从站设备故障

#### 异常响应示例（地址越界）
```
00 01 00 00 00 03 01 83 02
```

## 服务器实现示例

### Python简单服务器
```python
import socket
import struct

def handle_read_holding_registers(data, start_addr, count):
    """处理读保持寄存器请求"""
    # 模拟80字节数据（40个寄存器）
    registers = [0] * 200  # 200个寄存器
    
    # 设置工位一数据（偏移2 = 寄存器1）
    registers[1] = 0x0564  # 挡位5, 数量100
    registers[4] = 0x4445  # DE
    registers[5] = 0x5630  # V0
    registers[6] = 0x3031  # 01
    
    # 提取请求的寄存器
    result_regs = registers[start_addr:start_addr + count]
    
    # 转换为字节
    byte_count = count * 2
    data_bytes = b''.join(struct.pack('>H', reg) for reg in result_regs)
    
    return byte_count, data_bytes

def handle_write_multiple_registers(data, start_addr, count, values):
    """处理写多个寄存器请求"""
    print(f"写入 {count} 个寄存器到地址 {start_addr}")
    print(f"数据: {values.hex()}")
    return True

def modbus_server(port=10502):
    """Modbus TCP服务器"""
    sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    sock.bind(('127.0.0.1', port))
    sock.listen(5)
    
    print(f"Modbus TCP服务器启动在端口 {port}")
    
    while True:
        client, addr = sock.accept()
        print(f"客户端连接: {addr}")
        
        try:
            while True:
                # 接收请求
                request = client.recv(1024)
                if not request:
                    break
                
                print(f"收到请求: {request.hex()}")
                
                # 解析MBAP头
                trans_id = request[0:2]
                proto_id = request[2:4]
                length = struct.unpack('>H', request[4:6])[0]
                unit_id = request[6]
                func_code = request[7]
                
                response = None
                
                # 功能码 0x03: 读保持寄存器
                if func_code == 0x03:
                    start_addr = struct.unpack('>H', request[8:10])[0]
                    reg_count = struct.unpack('>H', request[10:12])[0]
                    
                    byte_count, data_bytes = handle_read_holding_registers(
                        request, start_addr, reg_count)
                    
                    # 构造响应
                    response = (
                        trans_id +                          # 事务ID
                        proto_id +                          # 协议ID
                        struct.pack('>H', 3 + byte_count) + # 长度
                        bytes([unit_id]) +                  # 单元ID
                        bytes([func_code]) +                # 功能码
                        bytes([byte_count]) +               # 字节数
                        data_bytes                          # 数据
                    )
                
                # 功能码 0x10: 写多个寄存器
                elif func_code == 0x10:
                    start_addr = struct.unpack('>H', request[8:10])[0]
                    reg_count = struct.unpack('>H', request[10:12])[0]
                    byte_count = request[12]
                    values = request[13:13+byte_count]
                    
                    handle_write_multiple_registers(
                        request, start_addr, reg_count, values)
                    
                    # 构造响应
                    response = (
                        trans_id +                  # 事务ID
                        proto_id +                  # 协议ID
                        struct.pack('>H', 6) +      # 长度
                        bytes([unit_id]) +          # 单元ID
                        bytes([func_code]) +        # 功能码
                        request[8:12]               # 起始地址和寄存器数
                    )
                
                else:
                    # 不支持的功能码
                    response = (
                        trans_id +
                        proto_id +
                        struct.pack('>H', 3) +
                        bytes([unit_id]) +
                        bytes([func_code + 0x80]) +  # 异常码
                        bytes([0x01])                # 非法功能码
                    )
                
                if response:
                    print(f"发送响应: {response.hex()}")
                    client.send(response)
        
        except Exception as e:
            print(f"错误: {e}")
        finally:
            client.close()
            print("客户端断开")

if __name__ == '__main__':
    modbus_server(10502)
```

### C# 简单服务器
```csharp
using System;
using System.Net;
using System.Net.Sockets;
using System.Linq;

class ModbusServer
{
    private ushort[] registers = new ushort[200]; // 200个寄存器
    
    public void Start(int port = 10502)
    {
        var listener = new TcpListener(IPAddress.Parse("127.0.0.1"), port);
        listener.Start();
        Console.WriteLine($"Modbus TCP服务器启动在端口 {port}");
        
        // 初始化工位一数据（偏移2 = 寄存器1）
        registers[1] = 0x0564;  // 挡位5, 数量100
        registers[4] = 0x4445;  // DE
        registers[5] = 0x5630;  // V0
        registers[6] = 0x3031;  // 01
        
        while (true)
        {
            var client = listener.AcceptTcpClient();
            Console.WriteLine("客户端已连接");
            
            var stream = client.GetStream();
            var buffer = new byte[1024];
            
            try
            {
                while (true)
                {
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;
                    
                    Console.WriteLine($"收到请求: {BitConverter.ToString(buffer, 0, bytesRead)}");
                    
                    var response = ProcessRequest(buffer, bytesRead);
                    if (response != null)
                    {
                        Console.WriteLine($"发送响应: {BitConverter.ToString(response)}");
                        stream.Write(response, 0, response.Length);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"错误: {ex.Message}");
            }
            finally
            {
                client.Close();
                Console.WriteLine("客户端断开");
            }
        }
    }
    
    private byte[] ProcessRequest(byte[] request, int length)
    {
        if (length < 8) return null;
        
        var transId = request.Take(2).ToArray();
        var protoId = request.Skip(2).Take(2).ToArray();
        var unitId = request[6];
        var funcCode = request[7];
        
        if (funcCode == 0x03) // 读保持寄存器
        {
            var startAddr = (ushort)((request[8] << 8) | request[9]);
            var regCount = (ushort)((request[10] << 8) | request[11]);
            
            var byteCount = (byte)(regCount * 2);
            var data = new byte[byteCount];
            
            for (int i = 0; i < regCount; i++)
            {
                var reg = registers[startAddr + i];
                data[i * 2] = (byte)(reg >> 8);
                data[i * 2 + 1] = (byte)(reg & 0xFF);
            }
            
            var responseLength = (ushort)(3 + byteCount);
            return transId
                .Concat(protoId)
                .Concat(BitConverter.GetBytes(responseLength).Reverse())
                .Concat(new[] { unitId, funcCode, byteCount })
                .Concat(data)
                .ToArray();
        }
        else if (funcCode == 0x10) // 写多个寄存器
        {
            var startAddr = (ushort)((request[8] << 8) | request[9]);
            var regCount = (ushort)((request[10] << 8) | request[11]);
            var byteCount = request[12];
            
            for (int i = 0; i < regCount; i++)
            {
                var offset = 13 + i * 2;
                registers[startAddr + i] = (ushort)((request[offset] << 8) | request[offset + 1]);
            }
            
            Console.WriteLine($"写入 {regCount} 个寄存器到地址 {startAddr}");
            
            return transId
                .Concat(protoId)
                .Concat(new byte[] { 0x00, 0x06 })
                .Concat(new[] { unitId, funcCode })
                .Concat(request.Skip(8).Take(4))
                .ToArray();
        }
        
        return null;
    }
}
```

## 注意事项

1. **字节序**：Modbus TCP使用大端序（Big Endian）
2. **事务ID**：每次请求可以递增，响应会返回相同的事务ID
3. **单元ID**：通常为1，需要与RFID配置的SlaveId一致
4. **寄存器地址**：字节偏移 ÷ 2 = 寄存器地址
5. **数据长度**：写入20字节 = 10个寄存器
6. **字符串**：设备ID使用ASCII编码，不足10字节用`00`填充
7. **响应时机**：服务器必须在收到请求后立即响应
8. **连接保持**：Modbus TCP通常保持连接，支持多次请求/响应
