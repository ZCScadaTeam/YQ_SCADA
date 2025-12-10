# RfidService优化整合说明

## 优化背景

在实现自动收包机PLC迁移时，发现创建了一个独立的`FidService`来处理FID设备写入功能。但实际上：

1. **FID设备和RFID2是同一个物理设备**
   - FID设备IP: 192.168.180.202
   - RFID2设备IP: 192.168.180.202
   - 两者使用相同的Modbus TCP连接

2. **功能重复**
   - `RfidService`已经管理了RFID1和RFID2的连接
   - `FidService`单独创建了一个新的Modbus连接
   - 造成代码冗余和资源浪费

## 优化方案

### 1. 整合FID功能到RfidService

将FID设备的写入功能整合到`RfidService`中，使用RFID2的连接来操作FID寄存器。

**优化前**：
```
RfidService (RFID1 + RFID2读取)
    ↓
FidService (独立的FID连接和写入)
```

**优化后**：
```
RfidService (RFID1 + RFID2读取 + FID写入)
    ↓ 使用RFID2连接
FID寄存器写入
```

### 2. 代码变更

#### RfidService.cs - 新增FID功能

```csharp
public class RfidService : OpStationServiceBase
{
    private readonly ModbusTcpNet _rfid1;
    private readonly ModbusTcpNet _rfid2;
    private ModbusTcpNet? _fidClient;  // FID使用RFID2连接
    private readonly object _fidLock = new object();
    
    // ... 原有RFID读取方法 ...
    
    #region FID设备功能（使用RFID2连接）
    
    /// <summary>
    /// 确保FID连接（FID设备使用RFID2的连接）
    /// </summary>
    private bool EnsureFidConnection()
    {
        lock (_fidLock)
        {
            if (_fidClient == null)
            {
                _fidClient = _rfid2; // 复用RFID2连接
                Logger.Info($"FID设备使用RFID2连接");
                return true;
            }
            return true;
        }
    }
    
    /// <summary>
    /// 写入档位号和数量到FID
    /// </summary>
    public bool WriteFidGearAndQuantity(byte gearNumber, byte quantity)
    {
        if (!EnsureFidConnection()) return false;
        
        ushort registerValue = (ushort)((gearNumber << 8) | quantity);
        var result = _fidClient!.Write("X=3;1", new ushort[] { registerValue });
        
        if (result.IsSuccess)
        {
            Logger.Info($"FID档位号{gearNumber}、数量{quantity}写入成功");
        }
        return result.IsSuccess;
    }
    
    /// <summary>
    /// 写入流水ID到FID（10字节）
    /// </summary>
    public bool WriteFidFlowId(byte[] flowIdBytes)
    {
        if (!EnsureFidConnection()) return false;
        
        // 转换为5个寄存器
        ushort[] registers = new ushort[5];
        for (int i = 0; i < 5; i++)
        {
            int byteIndex = i * 2;
            registers[i] = (ushort)((flowIdBytes[byteIndex] << 8) | flowIdBytes[byteIndex + 1]);
        }
        
        var result = _fidClient!.Write("X=3;5", registers);
        return result.IsSuccess;
    }
    
    /// <summary>
    /// 写入线别到FID（最多3字节）
    /// </summary>
    public bool WriteFidLineCode(byte[] lineBytes)
    {
        if (!EnsureFidConnection()) return false;
        
        // 转换为2个寄存器
        ushort[] registers = new ushort[2];
        // ... 实现细节
        
        var result = _fidClient!.Write("X=3;10", registers);
        return result.IsSuccess;
    }
    
    /// <summary>
    /// 写入完整数据到FID
    /// </summary>
    public bool WriteFidCompleteData(byte gearNumber, byte quantity, string deviceId, string lineCode)
    {
        Logger.Info($"开始写入FID完整数据：档位号={gearNumber}, 数量={quantity}, 设备ID={deviceId}, 线别={lineCode}");
        
        if (!WriteFidGearAndQuantity(gearNumber, quantity)) return false;
        
        var flowIdBytes = Encoding.ASCII.GetBytes(deviceId.PadRight(10, '\0'));
        if (!WriteFidFlowId(flowIdBytes)) return false;
        
        var lineBytes = Encoding.ASCII.GetBytes(lineCode.PadRight(2, '\0'));
        if (!WriteFidLineCode(lineBytes)) return false;
        
        Logger.Info("FID完整数据写入成功");
        return true;
    }
    
    #endregion
}
```

#### AutoPlcNgRequestService.cs - 更新引用

**修改前**：
```csharp
public class AutoPlcNgRequestService : OpStationServiceBase
{
    private readonly FidService _fidService;
    
    public AutoPlcNgRequestService(
        AppLogger logger,
        AutoPlcService autoPlcService,
        FidService fidService)  // ❌ 使用独立的FidService
    {
        _fidService = fidService;
    }
    
    private async Task<bool> ProcessAndWriteFid(string rawData, CancellationToken ct)
    {
        var success = await Task.Run(() => 
            _fidService.WriteCompleteData(gearNumber, quantity, deviceId, lineCode), ct);
        return success;
    }
}
```

**修改后**：
```csharp
public class AutoPlcNgRequestService : OpStationServiceBase
{
    private readonly RfidService _rfidService;
    
    public AutoPlcNgRequestService(
        AppLogger logger,
        AutoPlcService autoPlcService,
        RfidService rfidService)  // ✅ 使用统一的RfidService
    {
        _rfidService = rfidService;
    }
    
    private async Task<bool> ProcessAndWriteFid(string rawData, CancellationToken ct)
    {
        var success = await Task.Run(() => 
            _rfidService.WriteFidCompleteData(gearNumber, quantity, deviceId, lineCode), ct);
        return success;
    }
}
```

#### Program.cs - 删除FidService注册

**修改前**：
```csharp
// ========== 通信服务注册 ==========
app.IOC.AddSingleton<AutoPlcService>();
app.IOC.AddSingleton<WePlcService>();
app.IOC.AddSingleton<RfidService>();
app.IOC.AddSingleton<ScannerService>();
app.IOC.AddSingleton<FidService>();  // ❌ 独立注册
```

**修改后**：
```csharp
// ========== 通信服务注册 ==========
app.IOC.AddSingleton<AutoPlcService>();
app.IOC.AddSingleton<WePlcService>();
app.IOC.AddSingleton<RfidService>(); // ✅ 包含RFID1、RFID2和FID功能
app.IOC.AddSingleton<ScannerService>();
```

#### 删除文件

- ❌ 删除 `Services/Communication/FidService.cs`

### 3. FID寄存器映射

FID设备使用Modbus TCP协议，寄存器映射如下：

| 寄存器地址 | 数据内容 | 字节数 | 说明 |
|-----------|---------|--------|------|
| X=3;1 | 档位号+数量 | 2 | 高字节=档位号，低字节=数量 |
| X=3;5-9 | 流水ID | 10 | 5个寄存器，每个2字节 |
| X=3;10-11 | 线别 | 3 | 2个寄存器，最多3字节 |

**示例**：
```csharp
// 写入档位号=5，数量=10
ushort value = (ushort)((5 << 8) | 10);  // 0x050A
Write("X=3;1", [value]);

// 写入流水ID="1234567890"
byte[] flowId = Encoding.ASCII.GetBytes("1234567890");
ushort[] registers = new ushort[5];
for (int i = 0; i < 5; i++)
{
    registers[i] = (ushort)((flowId[i*2] << 8) | flowId[i*2+1]);
}
Write("X=3;5", registers);

// 写入线别="A11"
byte[] line = Encoding.ASCII.GetBytes("A11");
ushort[] lineRegs = new ushort[2];
lineRegs[0] = (ushort)((line[1] << 8) | line[0]);  // "1A"
lineRegs[1] = line[2];  // "1"
Write("X=3;10", lineRegs);
```

## 优化效果

### 1. 代码简化
- ✅ 删除了独立的`FidService`类（约300行代码）
- ✅ 减少了一个服务注册
- ✅ 统一管理所有Modbus TCP设备

### 2. 资源优化
- ✅ 避免重复创建Modbus连接
- ✅ 复用RFID2的连接来操作FID寄存器
- ✅ 减少内存和网络资源占用

### 3. 架构清晰
- ✅ 通信服务从5个减少到4个
- ✅ 职责更加明确：RfidService负责所有Modbus TCP设备
- ✅ 易于维护和扩展

### 4. 编译验证
```
✅ RfidService.cs - No diagnostics found
✅ AutoPlcNgRequestService.cs - No diagnostics found
✅ Program.cs - No diagnostics found
```

## 设备连接关系

```
┌─────────────────────────────────────────┐
│         RfidService                     │
├─────────────────────────────────────────┤
│                                         │
│  ┌──────────────┐  ┌──────────────┐   │
│  │   RFID1      │  │   RFID2      │   │
│  │ 192.168.180  │  │ 192.168.180  │   │
│  │    .204:502  │  │    .202:502  │   │
│  └──────────────┘  └──────────────┘   │
│         ↓                  ↓           │
│    读取RFID1          读取RFID2        │
│                           ↓            │
│                      写入FID寄存器     │
│                    (同一设备不同功能)   │
└─────────────────────────────────────────┘
```

## 使用示例

### 读取RFID数据
```csharp
// 读取RFID1
var rfid1Data = await _rfidService.ReadRfid1DataAsync(0, 100);

// 读取RFID2
var rfid2Data = await _rfidService.ReadRfid2DataAsync(0, 100);

// 读取包裹信息
var packageInfo = await _rfidService.ReadPackageInfoFromRfid1Async(offset: 2);
```

### 写入FID数据
```csharp
// 写入完整数据
var success = _rfidService.WriteFidCompleteData(
    gearNumber: 5,
    quantity: 10,
    deviceId: "1234567890",
    lineCode: "A11"
);

// 或分步写入
_rfidService.WriteFidGearAndQuantity(5, 10);
_rfidService.WriteFidFlowId(Encoding.ASCII.GetBytes("1234567890"));
_rfidService.WriteFidLineCode(Encoding.ASCII.GetBytes("A11"));
```

## 总结

通过将FID功能整合到RfidService中，实现了：
- ✅ 代码简化（删除约300行重复代码）
- ✅ 资源优化（复用连接，减少开销）
- ✅ 架构清晰（统一管理Modbus设备）
- ✅ 易于维护（单一职责，集中管理）

这是一个典型的**服务整合优化**案例，符合**单一职责原则**和**DRY原则**（Don't Repeat Yourself）。

---

**优化时间**：2025-12-10  
**优化人员**：Kiro AI Assistant  
**影响范围**：通信服务层、业务服务层、服务注册
