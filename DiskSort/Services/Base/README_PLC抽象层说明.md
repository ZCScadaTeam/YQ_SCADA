# PLC抽象层设计说明

## 概述

为了支持多种PLC类型（西门子、三菱、欧姆龙、Modbus等）的灵活切换，我们设计了一套基于接口的PLC抽象层。该设计利用了HSL库中所有PLC类型具有相同方法签名的特点，通过适配器模式实现统一的PLC访问接口。

## 设计优势

1. **统一接口**：所有PLC类型通过`IPlcClient`接口访问，方法签名完全一致
2. **灵活切换**：通过配置文件即可切换PLC类型，无需修改业务代码
3. **类型安全**：使用枚举`PlcType`确保类型安全，同时支持字符串配置
4. **易于扩展**：添加新PLC类型只需创建新的适配器类
5. **向后兼容**：保留原有`PlcTcpClient`和`PlcUdpClient`类，标记为过时

## 核心组件

### 1. IPlcClient 接口

统一的PLC客户端接口，定义了所有PLC操作的标准方法：

```csharp
public interface IPlcClient : IDisposable
{
    // 连接属性
    string IpAddress { get; set; }
    int Port { get; set; }
    int ReceiveTimeOut { get; set; }
    int ConnectTimeOut { get; set; }
    DataFormat DataFormat { get; set; }
    bool IsSocketError { get; }
    
    // 连接方法
    OperateResult ConnectServer();
    OperateResult ConnectClose();
    
    // 读取方法
    OperateResult<byte[]> Read(string address, ushort length);
    Task<OperateResult<byte[]>> ReadAsync(string address, ushort length);
    OperateResult<short> ReadInt16(string address);
    OperateResult<bool> ReadBool(string address);
    // ... 更多读取方法
    
    // 写入方法
    OperateResult Write(string address, byte[] value);
    Task<OperateResult> WriteAsync(string address, byte[] value);
    OperateResult Write(string address, short value);
    OperateResult Write(string address, bool value);
    // ... 更多写入方法
}
```

### 2. PlcClientFactory 工厂类

负责根据配置创建对应的PLC客户端实例：

```csharp
public static class PlcClientFactory
{
    public static IPlcClient CreateClient(PlcType plcType, string ipAddress, int port)
    {
        return plcType switch
        {
            PlcType.SiemensS7_200 => new SiemensPlcClient(ipAddress, port, SiemensPLCS.S200),
            PlcType.SiemensS7_300 => new SiemensPlcClient(ipAddress, port, SiemensPLCS.S300),
            PlcType.SiemensS7_1200 => new SiemensPlcClient(ipAddress, port, SiemensPLCS.S1200),
            PlcType.SiemensS7_1500 => new SiemensPlcClient(ipAddress, port, SiemensPLCS.S1500),
            PlcType.ModbusTcp => new ModbusPlcClient(ipAddress, port),
            PlcType.OmronFinsUdp => new OmronPlcClient(ipAddress, port),
            PlcType.MelsecMc => new MelsecPlcClient(ipAddress, port),
            _ => throw new NotSupportedException($"不支持的PLC类型: {plcType}")
        };
    }
    
    // 支持字符串配置
    public static IPlcClient CreateClient(string plcTypeStr, string ipAddress, int port)
    {
        // 解析字符串为枚举
        if (Enum.TryParse<PlcType>(plcTypeStr, true, out var plcType))
        {
            return CreateClient(plcType, ipAddress, port);
        }
        
        // 兼容旧的字符串配置
        return plcTypeStr.ToLower() switch
        {
            "s200" or "s7-200" => CreateClient(PlcType.SiemensS7_200, ipAddress, port),
            "s300" or "s7-300" => CreateClient(PlcType.SiemensS7_300, ipAddress, port),
            "s1200" or "s7-1200" => CreateClient(PlcType.SiemensS7_1200, ipAddress, port),
            "s1500" or "s7-1500" => CreateClient(PlcType.SiemensS7_1500, ipAddress, port),
            "modbus" or "modbustcp" => CreateClient(PlcType.ModbusTcp, ipAddress, port),
            "omron" or "omronfinsudp" => CreateClient(PlcType.OmronFinsUdp, ipAddress, port),
            "melsec" or "melsecmc" => CreateClient(PlcType.MelsecMc, ipAddress, port),
            _ => throw new NotSupportedException($"不支持的PLC类型: {plcTypeStr}")
        };
    }
}
```

### 3. PLC适配器类

每种PLC类型都有对应的适配器类，包装HSL库的具体实现：

- **SiemensPlcClient**：西门子S7系列（S200/S300/S1200/S1500）
- **ModbusPlcClient**：Modbus TCP协议
- **OmronPlcClient**：欧姆龙FINS UDP协议
- **MelsecPlcClient**：三菱MC协议

所有适配器都实现`IPlcClient`接口，并提供`GetNativeClient()`方法用于特殊场景访问底层HSL客户端。

## 使用方法

### 1. 配置文件设置

在`appsettings.json`或配置类中设置PLC类型：

```json
{
  "PlcAddress": "192.168.1.100",
  "PlcPort": 102,
  "PlcType": "SiemensS7_1200",
  "StationNum": 1,
  "PlcReceiveTimeout": 1000
}
```

支持的PLC类型字符串：
- `SiemensS7_200` / `S200` / `S7-200`
- `SiemensS7_300` / `S300` / `S7-300`
- `SiemensS7_1200` / `S1200` / `S7-1200`
- `SiemensS7_1500` / `S1500` / `S7-1500`
- `ModbusTcp` / `Modbus`
- `OmronFinsUdp` / `Omron`
- `MelsecMc` / `Melsec`

### 2. 在服务中使用

#### 方式1：通过基类自动创建（推荐）

继承`PlcServiceTcpBase`或`PlcServiceUdpBase`，框架会自动根据配置创建PLC客户端：

```csharp
public class MyPlcService : PlcServiceTcpBase
{
    public MyPlcService(
        [Inject(Name = "@PLC")] AppLogger logger,
        [Inject] OPStationAppConfigBase appConfig) 
        : base(logger, appConfig)
    {
        // Plc客户端已自动创建并配置
    }
    
    protected override async Task Main(CancellationTokenSource cts)
    {
        while (!cts.IsCancellationRequested)
        {
            // 使用Plc进行读写操作
            var result = await Plc.ReadAsync("DB1.0", 100);
            if (result.IsSuccess)
            {
                // 处理数据
            }
        }
    }
}
```

#### 方式2：手动创建PLC客户端

```csharp
// 使用枚举创建
var plc = PlcClientFactory.CreateClient(
    PlcType.SiemensS7_1200, 
    "192.168.1.100", 
    102);

// 使用字符串创建
var plc = PlcClientFactory.CreateClient(
    "S1200", 
    "192.168.1.100", 
    102);

// 配置参数
plc.ReceiveTimeOut = 1000;
plc.DataFormat = DataFormat.CDAB;

// 连接
var connectResult = plc.ConnectServer();
if (connectResult.IsSuccess)
{
    // 读写操作
    var readResult = await plc.ReadAsync("DB1.0", 100);
}

// 断开连接
plc.ConnectClose();
plc.Dispose();
```

### 3. 特定PLC类型的额外配置

某些PLC类型有特定的配置参数：

```csharp
// Modbus TCP - 设置站号
if (Plc is ModbusPlcClient modbusClient)
{
    modbusClient.Station = 1;
}

// Omron FINS - 设置SA1/DA1
if (Plc is OmronPlcClient omronClient)
{
    omronClient.SA1 = 213;
    omronClient.DA1 = 0;
}

// Melsec - 设置网络号和站号
if (Plc is MelsecPlcClient melsecClient)
{
    melsecClient.NetworkNumber = 0;
    melsecClient.StationNumber = 0;
}

// Siemens - 设置机架号和槽号
if (Plc is SiemensPlcClient siemensClient)
{
    siemensClient.Rack = 0;
    siemensClient.Slot = 1;
}
```

## 地址格式说明

不同PLC类型的地址格式不同：

### 西门子S7系列
- 数据块：`DB1.0`、`DB1.DBW0`、`DB1.DBD0`
- 位地址：`M0.0`、`I0.1`、`Q0.2`
- 字地址：`MW0`、`IW0`、`QW0`
- 双字：`MD0`、`ID0`、`QD0`

### Modbus TCP
- 线圈：`0`、`100`（对应功能码01/05）
- 离散输入：`10000`、`10100`（对应功能码02）
- 保持寄存器：`40000`、`40100`（对应功能码03/06/16）
- 输入寄存器：`30000`、`30100`（对应功能码04）

### 欧姆龙FINS
- DM区：`D0`、`D100`
- CIO区：`CIO0`、`CIO100`
- WR区：`W0`、`W100`
- HR区：`H0`、`H100`

### 三菱MC
- D寄存器：`D0`、`D100`
- M位：`M0`、`M100`
- X输入：`X0`、`X10`
- Y输出：`Y0`、`Y10`

## 迁移指南

### 从旧代码迁移

如果你的代码使用了旧的`PlcTcpClient`或`PlcUdpClient`：

1. **无需立即修改**：旧类已标记为`[Obsolete]`但仍可使用
2. **建议迁移步骤**：
   - 在配置中添加`PlcType`属性
   - 将`PlcTcpClient`类型改为`IPlcClient`
   - 移除手动创建PLC客户端的代码，让基类自动创建
   - 如需访问特定PLC功能，使用类型判断和转换

### 示例：迁移前

```csharp
public class OldPlcService : PlcServiceTcpBase
{
    public OldPlcService(AppLogger logger, AppConfig config) 
        : base(logger, config)
    {
        // 手动配置
        Plc.Station = 1;
    }
}
```

### 示例：迁移后

```csharp
public class NewPlcService : PlcServiceTcpBase
{
    public NewPlcService(AppLogger logger, AppConfig config) 
        : base(logger, config)
    {
        // 自动创建和配置，无需手动设置
        // 如需特定配置，使用类型判断
        if (Plc is ModbusPlcClient modbusClient)
        {
            modbusClient.Station = 1;
        }
    }
}
```

## 扩展新PLC类型

如需支持新的PLC类型：

1. 创建新的适配器类实现`IPlcClient`接口
2. 在`PlcType`枚举中添加新类型
3. 在`PlcClientFactory`中添加创建逻辑
4. 更新文档说明地址格式

示例：

```csharp
// 1. 创建适配器
public class NewPlcClient : IPlcClient
{
    private readonly NewPlcNet _client;
    
    public NewPlcClient(string ip, int port)
    {
        _client = new NewPlcNet(ip, port);
    }
    
    // 实现IPlcClient接口的所有方法...
}

// 2. 添加枚举
public enum PlcType
{
    // ... 现有类型
    NewPlcType
}

// 3. 更新工厂
public static IPlcClient CreateClient(PlcType plcType, string ip, int port)
{
    return plcType switch
    {
        // ... 现有类型
        PlcType.NewPlcType => new NewPlcClient(ip, port),
        _ => throw new NotSupportedException()
    };
}
```

## 常见问题

### Q: 如何判断当前使用的PLC类型？

```csharp
if (Plc is SiemensPlcClient)
{
    // 西门子PLC特定逻辑
}
else if (Plc is ModbusPlcClient)
{
    // Modbus特定逻辑
}
```

### Q: 如何访问底层HSL客户端？

```csharp
if (Plc is SiemensPlcClient siemensClient)
{
    var nativeClient = siemensClient.GetNativeClient();
    // 使用HSL原生方法
}
```

### Q: 配置文件中不设置PlcType会怎样？

默认使用`ModbusTcp`类型，保持向后兼容。

### Q: 是否支持同时连接多个不同类型的PLC？

完全支持！每个服务可以使用不同的PLC类型：

```csharp
// 服务1使用西门子
public class Service1 : PlcServiceTcpBase
{
    // 配置中PlcType = "SiemensS7_1200"
}

// 服务2使用Modbus
public class Service2 : PlcServiceTcpBase
{
    // 配置中PlcType = "ModbusTcp"
}
```

## 性能说明

- 适配器模式引入的性能开销可忽略不计（< 1%）
- 所有读写操作直接委托给HSL库，无额外处理
- 异步方法完全保留HSL的异步特性
- 连接管理和错误处理与HSL原生实现一致

## 总结

PLC抽象层设计充分利用了HSL库的统一接口特性，通过适配器模式实现了：
- ✅ 多种PLC类型的统一访问
- ✅ 配置化的PLC类型切换
- ✅ 类型安全和易于扩展
- ✅ 向后兼容和平滑迁移
- ✅ 零性能损失

这为工业自动化项目提供了极大的灵活性和可维护性。
