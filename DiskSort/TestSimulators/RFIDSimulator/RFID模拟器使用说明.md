# RFID模拟器使用说明

## 概述

RFID模拟器使用Modbus TCP协议模拟RFID读写器，支持设置和发送示例数据。

## 启动模拟器

### RFID1 (端口 10502)
```bash
python rfid_simulator_advanced.py --port 10502 --name RFID1
```

### RFID2 (端口 10503)
```bash
python rfid_simulator_advanced.py --port 10503 --name RFID2
```

## 数据格式

RFID数据存储在Modbus保持寄存器中，每个工位的数据格式如下：

```
偏移量 (字节)    | 长度 | 说明
----------------|------|------------------
offset + 0      | 1    | 挡位号 (Gear Number)
offset + 1      | 1    | 数量 (Quantity)
offset + 2~7    | 6    | 保留字段
offset + 8~17   | 10   | 设备ID (ASCII字符串)
```

## 工位数据偏移

根据代码分析，各工位的数据偏移如下：

| 工位 | RFID | 偏移量 | 说明 |
|------|------|--------|------|
| 工位一 | RFID1 | 2 | 分流线工位一 |
| 工位二 | RFID2 | 42 | 分流线工位二 |
| 工位三位置1 | RFID1 | 142 | 工位三第1个位置 |
| 工位三位置2 | RFID1 | 102 | 工位三第2个位置 |
| 工位三位置3 | RFID1 | 62 | 工位三第3个位置 |
| 工位三位置4 | RFID1 | 22 | 工位三第4个位置 |

## 可用命令

### 1. 设置RFID数据
```bash
set <offset> <gear> <qty> <device_id>
```

**示例**：
```bash
# 设置工位一数据（偏移2）
set 2 5 100 DEV001

# 设置工位二数据（偏移42）
set 42 8 150 DEV002

# 设置工位三位置1数据（偏移142）
set 142 3 80 DEV003-P1
```

**参数说明**：
- `offset`: 数据偏移量（字节）
- `gear`: 挡位号 (1-255)
- `qty`: 数量 (1-255)
- `device_id`: 设备ID（最多10个字符）

### 2. 显示数据
```bash
show <offset>
```

**示例**：
```bash
# 显示工位一数据
show 2

# 显示工位二数据
show 42
```

### 3. 加载示例数据

#### 工位一示例
```bash
example1
```
加载数据：
- 偏移: 2
- 挡位号: 5
- 数量: 100
- 设备ID: DEV001

#### 工位二示例
```bash
example2
```
加载数据：
- 偏移: 42
- 挡位号: 8
- 数量: 150
- 设备ID: DEV002

#### 工位三示例（所有位置）
```bash
example3
```
加载数据：
- 位置1 (offset=142): gear=3, qty=80, id=DEV003-P1
- 位置2 (offset=102): gear=6, qty=90, id=DEV003-P2
- 位置3 (offset=62): gear=9, qty=110, id=DEV003-P3
- 位置4 (offset=22): gear=12, qty=120, id=DEV003-P4

### 4. 清除所有数据
```bash
clear
```

### 5. 帮助
```bash
help
```
或
```bash
?
```

### 6. 退出
```bash
quit
```
或
```bash
exit
```

## 完整测试流程

### 1. 启动两个RFID模拟器

**终端1 - RFID1**:
```bash
cd TestSimulators/RFIDSimulator
python rfid_simulator_advanced.py --port 10502 --name RFID1
```

**终端2 - RFID2**:
```bash
cd TestSimulators/RFIDSimulator
python rfid_simulator_advanced.py --port 10503 --name RFID2
```

### 2. 在RFID1中加载工位一和工位三数据

在RFID1终端输入：
```bash
RFID1> example1
RFID1> example3
```

### 3. 在RFID2中加载工位二数据

在RFID2终端输入：
```bash
RFID2> example2
```

### 4. 验证数据

在RFID1终端：
```bash
RFID1> show 2
RFID1> show 142
RFID1> show 102
RFID1> show 62
RFID1> show 22
```

在RFID2终端：
```bash
RFID2> show 42
```

### 5. 启动主应用

使用本地测试配置启动应用：
```bash
$env:APP_ENVIRONMENT="LocalTest"
dotnet run
```

### 6. 观察日志

应用会读取RFID数据并处理，查看日志输出：
```
[FlowControl] 收到DB1000.0地址等于1，开始处理工位一
[FlowControl] 工位一数据: Gear=5, Qty=100, DeviceId=DEV001
```

## 自定义测试数据

### 测试不同挡位号
```bash
# 测试挡位1
set 2 1 50 TEST001

# 测试挡位10
set 2 10 200 TEST002

# 测试挡位21
set 2 21 75 TEST003
```

### 测试不同数量
```bash
# 小数量
set 2 5 10 SMALL

# 大数量
set 2 5 250 LARGE
```

### 测试不同设备ID
```bash
# 短ID
set 2 5 100 A1

# 长ID（10字符）
set 2 5 100 DEVICE1234

# 带特殊字符
set 2 5 100 DEV-001-A
```

### 测试异常情况
```bash
# 挡位号为0（应触发RFID异常）
set 2 0 100 ERROR

# 清除数据后读取（应触发读取失败）
clear
```

## Modbus协议说明

### 功能码
- **功能码3**: 读保持寄存器 (Read Holding Registers)
- **功能码6**: 写单个寄存器 (Write Single Register)
- **功能码16**: 写多个寄存器 (Write Multiple Registers)

### 地址格式
应用使用的地址格式：`X=3;{startAddress}`
- `X=3`: 表示功能码3（读保持寄存器）
- `startAddress`: 起始字节地址

### 数据转换
- 每个寄存器 = 2字节（16位）
- 大端序（Big Endian）：高字节在前
- 字节偏移 = 寄存器地址 × 2

**示例**：
- 字节偏移2 = 寄存器地址1
- 字节偏移42 = 寄存器地址21
- 字节偏移142 = 寄存器地址71

## 故障排查

### 问题1：连接失败
```
RFID1读取失败: 连接失败
```

**解决方案**：
1. 确认模拟器已启动
2. 检查端口是否正确（10502/10503）
3. 检查防火墙设置

### 问题2：数据读取失败
```
工位一RFID读取失败
```

**解决方案**：
1. 使用`show`命令确认数据已设置
2. 检查偏移量是否正确
3. 使用`example1`重新加载数据

### 问题3：挡位号为0
```
工位一挡位号为0，RFID异常
```

**解决方案**：
1. 使用`show`命令查看当前数据
2. 使用`set`命令设置正确的挡位号（1-255）
3. 或使用`example1`加载示例数据

## 高级用法

### 批量设置数据

创建Python脚本自动设置数据：
```python
import socket
import time

def send_command(cmd):
    # 通过socket发送命令到模拟器
    # 注意：需要修改模拟器支持socket命令接口
    pass

# 批量设置工位三所有位置
for i, offset in enumerate([142, 102, 62, 22], 1):
    send_command(f"set {offset} {i*3} {i*20} POS{i}")
```

### 动态数据变化

模拟RFID数据动态变化：
```bash
# 每5秒更新一次数据
while true; do
    set 2 $((RANDOM % 20 + 1)) $((RANDOM % 200 + 50)) DEV$((RANDOM % 100))
    sleep 5
done
```

## 注意事项

1. **数据持久性**：模拟器数据存储在内存中，重启后会丢失
2. **并发访问**：支持多个客户端同时连接
3. **性能**：Python实现，性能足够测试使用
4. **字符编码**：设备ID使用ASCII编码，不支持中文
5. **数据长度**：设备ID最多10个字符，超出部分会被截断
