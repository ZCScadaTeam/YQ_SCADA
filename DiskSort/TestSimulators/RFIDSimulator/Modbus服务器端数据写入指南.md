# Modbus服务器端数据写入指南

## 核心概念

作为Modbus服务器（从站），你**不需要主动写入数据**。你只需要：
1. **维护寄存器数组**：在内存中保存数据
2. **响应读取请求**：当客户端读取时，返回寄存器中的数据
3. **响应写入请求**：当客户端写入时，更新寄存器中的数据

## 数据存储结构

### 寄存器数组（推荐200个寄存器 = 400字节）

```python
# Python示例
registers = [0] * 200  # 200个16位寄存器

# C#示例
ushort[] registers = new ushort[200];
```

### 各工位数据在寄存器中的位置

| 工位 | 字节偏移 | 寄存器起始地址 | 寄存器数量 | 说明 |
|------|---------|--------------|-----------|------|
| 工位一 | 2 | 1 | 10 | 寄存器1-10 |
| 工位二 | 42 | 21 | 10 | 寄存器21-30 |
| 工位三位置1 | 142 | 71 | 10 | 寄存器71-80 |
| 工位三位置2 | 102 | 51 | 10 | 寄存器51-60 |
| 工位三位置3 | 62 | 31 | 10 | 寄存器31-40 |
| 工位三位置4 | 22 | 11 | 10 | 寄存器11-20 |

## 如何在服务器端设置数据

### 方法1：初始化时设置（推荐）

在服务器启动时，直接在寄存器数组中设置数据。

#### Python示例

```python
# 初始化寄存器数组
registers = [0] * 200

def set_station_data(registers, reg_addr, gear, qty, device_id):
    """
    设置工位数据
    reg_addr: 寄存器起始地址（如工位一=1）
    gear: 挡位号
    qty: 数量
    device_id: 设备ID（最多10字符）
    """
    # 寄存器0: 挡位号(高字节) + 数量(低字节)
    registers[reg_addr] = (gear << 8) | qty
    
    # 寄存器1-3: 保留（全0）
    registers[reg_addr + 1] = 0
    registers[reg_addr + 2] = 0
    registers[reg_addr + 3] = 0
    
    # 寄存器4-8: 设备ID（10字节 = 5个寄存器）
    device_bytes = device_id.encode('ascii')[:10].ljust(10, b'\0')
    for i in range(5):
        high = device_bytes[i * 2]
        low = device_bytes[i * 2 + 1]
        registers[reg_addr + 4 + i] = (high << 8) | low

# 设置工位一数据（寄存器1开始）
set_station_data(registers, 1, gear=5, qty=100, device_id="DEV001")

# 设置工位二数据（寄存器21开始）
set_station_data(registers, 21, gear=8, qty=150, device_id="DEV002")

# 设置工位三位置1数据（寄存器71开始）
set_station_data(registers, 71, gear=3, qty=80, device_id="DEV003-P1")
```

#### C#示例

```csharp
// 初始化寄存器数组
ushort[] registers = new ushort[200];

void SetStationData(ushort[] registers, int regAddr, byte gear, byte qty, string deviceId)
{
    // 寄存器0: 挡位号(高字节) + 数量(低字节)
    registers[regAddr] = (ushort)((gear << 8) | qty);
    
    // 寄存器1-3: 保留（全0）
    registers[regAddr + 1] = 0;
    registers[regAddr + 2] = 0;
    registers[regAddr + 3] = 0;
    
    // 寄存器4-8: 设备ID（10字节 = 5个寄存器）
    var deviceBytes = Encoding.ASCII.GetBytes(deviceId.PadRight(10, '\0'));
    for (int i = 0; i < 5; i++)
    {
        ushort high = deviceBytes[i * 2];
        ushort low = deviceBytes[i * 2 + 1];
        registers[regAddr + 4 + i] = (ushort)((high << 8) | low);
    }
}

// 设置工位一数据（寄存器1开始）
SetStationData(registers, 1, 5, 100, "DEV001");

// 设置工位二数据（寄存器21开始）
SetStationData(registers, 21, 8, 150, "DEV002");

// 设置工位三位置1数据（寄存器71开始）
SetStationData(registers, 71, 3, 80, "DEV003-P1");
```

### 方法2：运行时动态更新

在服务器运行过程中，可以随时修改寄存器数组的值。

```python
# 动态更新工位一的挡位号
registers[1] = (10 << 8) | (registers[1] & 0xFF)  # 改为挡位10，保持数量不变

# 动态更新工位一的数量
registers[1] = (registers[1] & 0xFF00) | 200  # 保持挡位不变，改为数量200

# 完全更新工位一数据
set_station_data(registers, 1, gear=15, qty=250, device_id="NEWDEV")
```

## 完整的Modbus服务器示例

### Python完整示例

```python
import socket
import struct
import threading

class ModbusRFIDServer:
    def __init__(self, port=10502):
        self.port = port
        self.registers = [0] * 200  # 200个寄存器
        self.running = False
        
        # 初始化工位数据
        self.init_station_data()
    
    def init_station_data(self):
        """初始化各工位数据"""
        # 工位一（寄存器1）
        self.set_station_data(1, gear=5, qty=100, device_id="DEV001")
        
        # 工位二（寄存器21）
        self.set_station_data(21, gear=8, qty=150, device_id="DEV002")
        
        # 工位三位置1（寄存器71）
        self.set_station_data(71, gear=3, qty=80, device_id="DEV003-P1")
        
        # 工位三位置2（寄存器51）
        self.set_station_data(51, gear=6, qty=90, device_id="DEV003-P2")
        
        # 工位三位置3（寄存器31）
        self.set_station_data(31, gear=9, qty=110, device_id="DEV003-P3")
        
        # 工位三位置4（寄存器11）
        self.set_station_data(11, gear=12, qty=120, device_id="DEV003-P4")
        
        print("✓ 已初始化所有工位数据")
    
    def set_station_data(self, reg_addr, gear, qty, device_id):
        """设置工位数据"""
        # 寄存器0: 挡位号 + 数量
        self.registers[reg_addr] = (gear << 8) | qty
        
        # 寄存器1-3: 保留
        self.registers[reg_addr + 1] = 0
        self.registers[reg_addr + 2] = 0
        self.registers[reg_addr + 3] = 0
        
        # 寄存器4-8: 设备ID
        device_bytes = device_id.encode('ascii')[:10].ljust(10, b'\0')
        for i in range(5):
            high = device_bytes[i * 2]
            low = device_bytes[i * 2 + 1]
            self.registers[reg_addr + 4 + i] = (high << 8) | low
        
        print(f"  寄存器{reg_addr}: 挡位={gear}, 数量={qty}, ID={device_id}")
    
    def start(self):
        """启动服务器"""
        self.running = True
        sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        sock.bind(('127.0.0.1', self.port))
        sock.listen(5)
        
        print(f"✓ Modbus RFID服务器启动在端口 {self.port}")
        print()
        
        while self.running:
            try:
                client, addr = sock.accept()
                print(f"客户端连接: {addr}")
                threading.Thread(target=self.handle_client, args=(client,)).start()
            except:
                break
    
    def handle_client(self, client):
        """处理客户端请求"""
        try:
            while self.running:
                request = client.recv(1024)
                if not request:
                    break
                
                response = self.process_request(request)
                if response:
                    client.send(response)
        except:
            pass
        finally:
            client.close()
    
    def process_request(self, request):
        """处理Modbus请求"""
        if len(request) < 8:
            return None
        
        trans_id = request[0:2]
        proto_id = request[2:4]
        unit_id = request[6]
        func_code = request[7]
        
        if func_code == 0x03:  # 读保持寄存器
            start_addr = struct.unpack('>H', request[8:10])[0]
            reg_count = struct.unpack('>H', request[10:12])[0]
            
            # 读取寄存器数据
            byte_count = reg_count * 2
            data = bytearray()
            for i in range(reg_count):
                reg = self.registers[start_addr + i]
                data.append((reg >> 8) & 0xFF)
                data.append(reg & 0xFF)
            
            # 构造响应
            response = (
                trans_id +
                proto_id +
                struct.pack('>H', 3 + byte_count) +
                bytes([unit_id, func_code, byte_count]) +
                data
            )
            
            print(f"  读取: 寄存器{start_addr}, 数量{reg_count}")
            return response
        
        elif func_code == 0x10:  # 写多个寄存器
            start_addr = struct.unpack('>H', request[8:10])[0]
            reg_count = struct.unpack('>H', request[10:12])[0]
            byte_count = request[12]
            
            # 写入寄存器
            for i in range(reg_count):
                offset = 13 + i * 2
                self.registers[start_addr + i] = (request[offset] << 8) | request[offset + 1]
            
            # 构造响应
            response = (
                trans_id +
                proto_id +
                struct.pack('>H', 6) +
                bytes([unit_id, func_code]) +
                request[8:12]
            )
            
            print(f"  写入: 寄存器{start_addr}, 数量{reg_count}")
            return response
        
        return None

# 使用示例
if __name__ == '__main__':
    server = ModbusRFIDServer(port=10502)
    server.start()
```

### 运行服务器

```bash
# 启动RFID1服务器
python modbus_rfid_server.py

# 在另一个终端启动RFID2服务器
python modbus_rfid_server.py --port 10503
```

## 数据验证

### 验证工位一数据

使用Modbus客户端工具或你的应用读取：

**读取请求**：
```
地址: 寄存器1
数量: 10个寄存器
```

**期望响应**（工位一：挡位5，数量100，DEV001）：
```
寄存器1:  05 64  (挡位5, 数量100)
寄存器2:  00 00  (保留)
寄存器3:  00 00  (保留)
寄存器4:  00 00  (保留)
寄存器5:  44 45  (DE)
寄存器6:  56 30  (V0)
寄存器7:  30 31  (01)
寄存器8:  00 00
寄存器9:  00 00
寄存器10: 00 00
```

## 快速测试命令

### 使用Python测试读取

```python
from pymodbus.client.sync import ModbusTcpClient

client = ModbusTcpClient('127.0.0.1', port=10502)
client.connect()

# 读取工位一数据（寄存器1，读10个）
result = client.read_holding_registers(1, 10, unit=1)
if result.isError():
    print("读取失败")
else:
    print("寄存器值:", [hex(r) for r in result.registers])
    
    # 解析数据
    gear = (result.registers[0] >> 8) & 0xFF
    qty = result.registers[0] & 0xFF
    
    # 提取设备ID
    device_bytes = bytearray()
    for i in range(4, 9):
        device_bytes.append((result.registers[i] >> 8) & 0xFF)
        device_bytes.append(result.registers[i] & 0xFF)
    device_id = device_bytes.decode('ascii').rstrip('\0')
    
    print(f"挡位号: {gear}")
    print(f"数量: {qty}")
    print(f"设备ID: {device_id}")

client.close()
```

## 关键要点

1. **服务器是被动的**：不主动发送数据，只响应客户端请求
2. **数据存储在寄存器数组**：维护一个内存数组即可
3. **初始化时设置数据**：在服务器启动时设置好各工位数据
4. **响应读取请求**：客户端读取时，从寄存器数组返回数据
5. **支持写入**：客户端也可以写入数据到寄存器数组
6. **字节序**：使用大端序（高字节在前）
7. **寄存器地址**：字节偏移 ÷ 2 = 寄存器地址

## 总结

作为Modbus服务器，你只需要：
1. 创建寄存器数组
2. 在数组中设置好各工位的数据
3. 启动TCP服务器监听端口
4. 响应客户端的读写请求

**不需要主动发送数据**，客户端会主动来读取！
