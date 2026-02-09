# 设计文档

## 概述

PLC数据采集平台是一个基于.NET 8和Avalonia UI的桌面应用程序，用于实时监控多个西门子PLC的报警信息和设备状态。系统采用异步并发架构，为每个PLC维护独立的连接和采集任务，通过批量读取优化通信效率，并将数据持久化到本地SQLite数据库。系统支持将报警数据上传到MES系统，并提供实时监控和历史查询的UI界面。

### 核心特性

- **多PLC并发采集**: 支持10+个PLC同时独立采集，互不影响
- **高效批量读取**: 按DB块批量读取报警地址，单个PLC扫描周期<500ms
- **灵活配置管理**: Excel配置报警地址，JSON配置PLC连接参数
- **本地数据持久化**: SQLite数据库存储报警历史，支持离线运行
- **MES系统集成**: 异步上传报警数据到MES接口，带重试机制
- **现代化UI界面**: 保留现有Avalonia UI框架，提供实时监控和历史查询功能

## 架构

### 系统架构图

```
┌─────────────────────────────────────────────────────────────────┐
│                         UI Layer (Avalonia)                      │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │ 实时报警视图  │  │ 设备状态视图  │  │ 历史查询视图  │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
└─────────────────────────────────────────────────────────────────┘
                              │
┌─────────────────────────────────────────────────────────────────┐
│                      Service Layer                               │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │           PlcDataCollectionService (主服务)              │   │
│  │  - 管理所有PLC采集任务                                    │   │
│  │  - 协调各个子服务                                         │   │
│  └──────────────────────────────────────────────────────────┘   │
│                              │                                   │
│  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐       │
│  │ AlarmCollector│  │ StatusCollector│  │ MesUploadService│     │
│  │   Service     │  │    Service     │  │                │     │
│  └───────────────┘  └───────────────┘  └───────────────┘       │
└─────────────────────────────────────────────────────────────────┘
                              │
┌─────────────────────────────────────────────────────────────────┐
│                    Infrastructure Layer                          │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │ PlcConnection│  │ AlarmConfig  │  │   Database   │          │
│  │     Pool     │  │   Loader     │  │   Service    │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
│                                                                  │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │ AddressParser│  │ StateManager │  │    Logger    │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
└─────────────────────────────────────────────────────────────────┘
                              │
┌─────────────────────────────────────────────────────────────────┐
│                      External Systems                            │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │  PLC 1-10    │  │  MES System  │  │ SQLite DB    │          │
│  │ (Siemens)    │  │              │  │              │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
└─────────────────────────────────────────────────────────────────┘
```

### 分层说明

#### UI层 (Avalonia MVVM)
- **实时报警视图**: 显示最近100条报警，自动刷新
- **设备状态视图**: 显示所有PLC连接状态和关键参数
- **历史查询视图**: 支持时间范围、PLC筛选、导出Excel

#### 服务层
- **PlcDataCollectionService**: 主协调服务，管理所有采集任务生命周期
- **AlarmCollectorService**: 报警采集服务，为每个PLC创建独立采集任务
- **StatusCollectorService**: 设备状态采集服务
- **MesUploadService**: MES上传服务，异步队列处理

#### 基础设施层
- **PlcConnectionPool**: PLC连接池，管理所有PLC连接
- **AlarmConfigLoader**: Excel配置加载器
- **AddressParser**: 地址格式转换器 (DBnBit-XXYYZZ → DB.XX.YY.Z)
- **StateManager**: 报警状态管理器，检测状态变化
- **DatabaseService**: SQLite数据库访问服务

## 组件和接口

### 核心组件

#### 1. PlcConnectionPool (PLC连接池)

```csharp
public class PlcConnectionPool : IDisposable
{
    private readonly Dictionary<string, PlcConnection> _connections;
    private readonly ILogger<PlcConnectionPool> _logger;
    
    // 初始化连接池
    public Task InitializeAsync(List<PlcConfig> configs);
    
    // 获取PLC连接
    public PlcConnection GetConnection(string plcName);
    
    // 检查连接状态
    public bool IsConnected(string plcName);
    
    // 重新连接
    public Task<bool> ReconnectAsync(string plcName);
    
    // 释放所有连接
    public void Dispose();
}

public class PlcConnection
{
    public string Name { get; set; }
    public string IpAddress { get; set; }
    public IPlcClient Client { get; set; }
    public bool IsOnline { get; set; }
    public DateTime LastCommunicationTime { get; set; }
    public int ReconnectAttempts { get; set; }
}
```

#### 2. AddressParser (地址解析器)

```csharp
public class AddressParser
{
    // 解析自定义格式到西门子格式
    // DBnBit-1900000 → DB19.0.0
    // DBnBit-1900024 → DB19.2.4
    public static SiemensAddress Parse(string customAddress);
    
    // 批量解析
    public static List<SiemensAddress> ParseBatch(List<string> customAddresses);
    
    // 验证地址格式
    public static bool Validate(string customAddress);
}

public class SiemensAddress
{
    public int DbBlock { get; set; }      // DB块号
    public int ByteOffset { get; set; }   // 字节偏移
    public int BitOffset { get; set; }    // 位偏移
    public string FullAddress { get; set; } // 完整地址 "DB19.0.0"
}
```

#### 3. AlarmConfigLoader (报警配置加载器)

```csharp
public class AlarmConfigLoader
{
    private readonly ILogger<AlarmConfigLoader> _logger;
    
    // 从Excel加载报警配置
    public Task<List<AlarmDefinition>> LoadFromExcelAsync(string filePath);
    
    // 热重载配置
    public Task<List<AlarmDefinition>> ReloadAsync();
    
    // 验证配置
    public ValidationResult Validate(List<AlarmDefinition> definitions);
}

public class AlarmDefinition
{
    public string CustomAddress { get; set; }    // DBnBit-1900000
    public SiemensAddress ParsedAddress { get; set; } // DB19.0.0
    public string Description { get; set; }      // 报警描述
    public int Level { get; set; }               // 报警级别
    public string Category { get; set; }         // 报警类别
}
```

#### 4. AlarmCollectorService (报警采集服务)

```csharp
public class AlarmCollectorService : BackgroundService
{
    private readonly PlcConnectionPool _connectionPool;
    private readonly AlarmConfigLoader _configLoader;
    private readonly StateManager _stateManager;
    private readonly DatabaseService _databaseService;
    private readonly MesUploadService _mesUploadService;
    private readonly ILogger<AlarmCollectorService> _logger;
    
    // 为每个PLC启动独立采集任务
    protected override async Task ExecuteAsync(CancellationToken stoppingToken);
    
    // 单个PLC的采集循环
    private async Task CollectPlcAlarmsAsync(string plcName, CancellationToken ct);
    
    // 批量读取报警数据
    private async Task<Dictionary<string, bool>> BatchReadAlarmsAsync(
        PlcConnection connection, 
        List<AlarmDefinition> alarms);
    
    // 处理报警状态变化
    private async Task ProcessAlarmChangesAsync(
        string plcName,
        Dictionary<string, bool> currentStates);
}
```

#### 5. StateManager (状态管理器)

```csharp
public class StateManager
{
    private readonly ConcurrentDictionary<string, AlarmState> _alarmStates;
    private readonly DatabaseService _databaseService;
    
    // 检测状态变化
    public List<AlarmChange> DetectChanges(
        string plcName, 
        Dictionary<string, bool> currentStates);
    
    // 更新状态
    public void UpdateStates(string plcName, Dictionary<string, bool> newStates);
    
    // 从数据库加载最后状态
    public Task LoadLastStatesAsync();
    
    // 获取当前状态
    public bool GetCurrentState(string plcName, string address);
}

public class AlarmState
{
    public string PlcName { get; set; }
    public string Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime LastChangeTime { get; set; }
}

public class AlarmChange
{
    public string PlcName { get; set; }
    public string Address { get; set; }
    public string Description { get; set; }
    public bool OldState { get; set; }
    public bool NewState { get; set; }
    public DateTime ChangeTime { get; set; }
}
```

#### 6. MesUploadService (MES上传服务)

```csharp
public class MesUploadService : BackgroundService
{
    private readonly Channel<AlarmUploadRequest> _uploadQueue;
    private readonly HttpClient _httpClient;
    private readonly DatabaseService _databaseService;
    private readonly ILogger<MesUploadService> _logger;
    
    // 队列上传请求
    public void QueueUpload(AlarmUploadRequest request);
    
    // 后台处理上传队列
    protected override async Task ExecuteAsync(CancellationToken stoppingToken);
    
    // 上传到MES
    private async Task<bool> UploadToMesAsync(AlarmUploadRequest request);
    
    // 重试逻辑（指数退避）
    private async Task<bool> RetryUploadAsync(AlarmUploadRequest request, int maxRetries);
}

public class AlarmUploadRequest
{
    public int AlarmRecordId { get; set; }
    public string PlcName { get; set; }
    public string AlarmCode { get; set; }
    public string Description { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsActive { get; set; }
    public int RetryCount { get; set; }
}
```

### 配置模型

#### PlcConfig (PLC配置)

```json
{
  "PlcConfigs": [
    {
      "Name": "立库1",
      "IpAddress": "192.168.180.130",
      "Port": 102,
      "PlcType": "S1200",
      "ScanInterval": 200,
      "ReconnectInterval": 5000,
      "Timeout": 3000,
      "AlarmConfigFile": "Assets/AlarmConfigs/立库1报警配置.xlsx"
    }
  ],
  "MesConfig": {
    "BaseUrl": "http://mes-server/api",
    "AlarmUploadEndpoint": "/alarms/upload",
    "StatusUploadEndpoint": "/status/upload",
    "Timeout": 5000,
    "MaxRetries": 3
  },
  "DatabaseConfig": {
    "ConnectionString": "Data Source=DataCollection.db",
    "EnableAutoMigration": true
  }
}
```

## 数据模型

### 数据库表结构

#### AlarmRecords (报警记录表)

```csharp
[SugarTable("AlarmRecords")]
public class AlarmRecord
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }
    
    // PLC信息
    public string PlcName { get; set; }
    public string PlcIpAddress { get; set; }
    
    // 报警信息
    public string AlarmAddress { get; set; }
    public string AlarmCode { get; set; }
    public string AlarmDescription { get; set; }
    public int AlarmLevel { get; set; }
    public string AlarmCategory { get; set; }
    
    // 状态信息
    public bool IsActive { get; set; }
    public DateTime ActivationTime { get; set; }
    public DateTime? DeactivationTime { get; set; }
    public int Duration { get; set; } // 持续时间(秒)
    
    // MES同步状态
    public bool IsSyncedToMes { get; set; }
    public DateTime? MesSyncTime { get; set; }
    public int MesSyncRetries { get; set; }
    
    // 审计字段
    public DateTime CreateTime { get; set; }
    public DateTime UpdateTime { get; set; }
}
```

#### PlcStatusRecords (设备状态记录表)

```csharp
[SugarTable("PlcStatusRecords")]
public class PlcStatusRecord
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }
    
    public string PlcName { get; set; }
    public string PlcIpAddress { get; set; }
    public bool IsOnline { get; set; }
    public DateTime LastCommunicationTime { get; set; }
    public int ActiveAlarmCount { get; set; }
    public string StatusData { get; set; } // JSON格式的状态数据
    public DateTime RecordTime { get; set; }
}
```

#### AlarmStateCache (报警状态缓存表)

```csharp
[SugarTable("AlarmStateCache")]
public class AlarmStateCache
{
    [SugarColumn(IsPrimaryKey = true)]
    public string Key { get; set; } // PlcName_Address
    
    public string PlcName { get; set; }
    public string Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime LastChangeTime { get; set; }
    public DateTime UpdateTime { get; set; }
}
```

### 内存数据结构

#### BatchReadRequest (批量读取请求)

```csharp
public class BatchReadRequest
{
    public int DbBlock { get; set; }
    public int StartByte { get; set; }
    public int ByteCount { get; set; }
    public List<AlarmDefinition> Alarms { get; set; }
}

public class BatchReadResult
{
    public bool Success { get; set; }
    public byte[] Data { get; set; }
    public Dictionary<string, bool> AlarmStates { get; set; }
    public string ErrorMessage { get; set; }
}
```

## 批量读取优化策略

### 地址分组算法

报警地址按DB块分组，每个DB块内按字节范围批量读取：

```
示例报警地址：
- DBnBit-1900000 → DB19.0.0
- DBnBit-1900001 → DB19.0.1
- DBnBit-1900024 → DB19.2.4
- DBnBit-1900025 → DB19.2.5

分组结果：
DB19: 读取 DB19.0 开始，长度3字节 (覆盖0.0到2.7)

优化效果：
- 单次读取替代多次单点读取
- 减少网络往返次数
- 提高扫描速度
```

### 批量读取流程

```
1. 加载报警配置
   ↓
2. 按DB块分组地址
   ↓
3. 计算每组的字节范围
   ↓
4. 批量读取字节数组
   ↓
5. 解析字节数组提取各位状态
   ↓
6. 返回地址→状态映射
```

## 错误处理

### 错误分类和处理策略

#### 1. PLC通信错误
- **连接失败**: 标记PLC离线，启动指数退避重连(1s, 2s, 4s, 8s, 最大30s)
- **读取超时**: 记录错误日志，跳过本次扫描，继续下一个PLC
- **数据解析错误**: 记录详细错误信息，使用上次有效数据

#### 2. 数据库错误
- **写入失败**: 将记录加入内存队列，定期重试
- **连接断开**: 尝试重新连接，队列缓存最多1000条记录
- **磁盘空间不足**: 记录严重错误，通知管理员

#### 3. MES上传错误
- **网络错误**: 指数退避重试，最多3次
- **服务器错误(5xx)**: 延迟重试，保留在队列中
- **客户端错误(4xx)**: 记录错误，标记为失败，不再重试

#### 4. 配置错误
- **Excel文件不存在**: 记录错误，使用空配置启动
- **地址格式错误**: 跳过无效地址，记录警告
- **JSON配置无效**: 拒绝启动，显示验证错误

### 错误恢复机制

```csharp
public class ErrorRecoveryManager
{
    // 指数退避计算
    public TimeSpan CalculateBackoff(int attemptCount, TimeSpan maxDelay);
    
    // 断路器模式
    public bool ShouldAttemptOperation(string operationKey);
    
    // 健康检查
    public Task<HealthCheckResult> CheckSystemHealthAsync();
}
```

## 测试策略

### 单元测试

#### AddressParser测试
- 测试各种有效地址格式转换
- 测试无效地址格式异常处理
- 测试边界值(DB999, Byte65535, Bit7)

#### StateManager测试
- 测试状态变化检测逻辑
- 测试并发状态更新
- 测试状态持久化和恢复

#### BatchReadOptimizer测试
- 测试地址分组算法
- 测试字节范围计算
- 测试位提取逻辑

### 集成测试

#### PLC通信测试
- 使用模拟PLC服务器测试连接
- 测试批量读取功能
- 测试错误处理和重连机制

#### 数据库测试
- 测试报警记录CRUD操作
- 测试并发写入
- 测试事务处理

#### MES上传测试
- 使用Mock HTTP服务器测试上传
- 测试重试机制
- 测试队列处理

### 性能测试

#### 扫描周期测试
- 测试单个PLC扫描时间<500ms
- 测试10个PLC并发扫描
- 测试1000个报警地址的处理性能

#### 内存测试
- 测试长时间运行内存稳定性
- 测试队列缓存上限
- 测试状态缓存大小

#### 压力测试
- 测试高频报警变化场景
- 测试MES服务不可用场景
- 测试数据库写入压力


## 正确性属性

*属性是一个特征或行为，应该在系统的所有有效执行中保持为真——本质上是关于系统应该做什么的正式陈述。属性作为人类可读规范和机器可验证正确性保证之间的桥梁。*

### 属性 1: PLC连接失败隔离性
*对于任意*PLC连接失败场景，系统应该继续处理其他PLC的数据采集任务而不中断
**验证: 需求 1.2**

### 属性 2: PLC重连自动恢复
*对于任意*PLC从离线到在线的状态转换，系统应该自动恢复该PLC的数据采集任务
**验证: 需求 1.3**

### 属性 3: 地址批量分组优化
*对于任意*一组报警地址，系统应该按DB块分组并计算最小字节范围进行批量读取
**验证: 需求 2.1, 2.2**

### 属性 4: 批量数据正确解析
*对于任意*批量读取的字节数组和地址列表，系统应该正确提取每个地址对应位的布尔状态
**验证: 需求 2.3**

### 属性 5: 字节级读取策略
*对于任意*DB块读取操作，系统应该调用字节范围读取API而不是单个位读取API
**验证: 需求 2.5**

### 属性 6: 地址格式转换正确性
*对于任意*有效的自定义格式地址(DBnBit-XXYYZZ)，地址解析器应该正确提取DB块、字节偏移和位偏移
**验证: 需求 3.2, 9.3**

### 属性 7: 报警激活记录完整性
*对于任意*报警从false变为true的状态变化，系统应该在数据库中创建包含所有必需字段(时间戳、PLC标识符、地址、描述、状态)的激活记录
**验证: 需求 4.1, 4.3**

### 属性 8: 报警解除记录完整性
*对于任意*报警从true变为false的状态变化，系统应该在数据库中创建包含所有必需字段的解除记录
**验证: 需求 4.2, 4.3**

### 属性 9: 数据库写入失败恢复
*对于任意*数据库写入失败场景，系统应该将报警记录加入内存队列并在后续重试
**验证: 需求 4.5**

### 属性 10: MES上传触发一致性
*对于任意*检测到的报警状态变化，系统应该创建相应的MES上传请求
**验证: 需求 5.1**

### 属性 11: MES上传指数退避
*对于任意*MES上传失败场景，系统的重试间隔应该符合指数退避规律(每次重试间隔翻倍)
**验证: 需求 5.2**

### 属性 12: MES上传数据完整性
*对于任意*MES上传请求，应该包含所有必需字段(PLC标识符、时间戳、报警代码、描述)
**验证: 需求 5.4**

### 属性 13: MES同步状态更新
*对于任意*成功的MES上传，对应的数据库报警记录应该被标记为已同步
**验证: 需求 5.5**

### 属性 14: 状态地址采集完整性
*对于任意*配置的设备状态地址集合，系统应该读取所有配置的地址
**验证: 需求 6.1**

### 属性 15: 多数据类型支持
*对于任意*支持的数据类型(bool、int、float、string)的状态地址，系统应该能够正确读取和解析
**验证: 需求 6.3**

### 属性 16: 状态上传重试策略
*对于任意*状态上传失败场景，系统应该根据配置的重试策略执行重试
**验证: 需求 6.4**

### 属性 17: 地址解析器一致性
*对于任意*状态地址和报警地址，系统应该使用相同的地址解析逻辑
**验证: 需求 6.5**

### 属性 18: 操作日志记录完整性
*对于任意*数据采集操作，系统应该写入结构化日志条目
**验证: 需求 7.1**

### 属性 19: 连接事件日志时间戳
*对于任意*PLC连接状态变化，系统应该记录包含时间戳的连接事件日志
**验证: 需求 7.2**

### 属性 20: 报警日志级别正确性
*对于任意*检测到的报警，系统应该在INFO级别记录日志
**验证: 需求 7.3**

### 属性 21: 错误日志详细性
*对于任意*发生的错误，系统应该在ERROR级别记录包含堆栈跟踪的详细日志
**验证: 需求 7.4**

### 属性 22: 配置验证完整性
*对于任意*配置更改，系统应该在应用前验证所有必需字段
**验证: 需求 8.5**

### 属性 23: 状态比较执行
*对于任意*报警数据读取，系统应该将当前状态与先前状态进行比较
**验证: 需求 10.1**

### 属性 24: 状态不变时无操作
*对于任意*报警状态未改变的情况，系统不应该触发数据库写入或MES上传
**验证: 需求 10.2**

### 属性 25: 状态变化触发操作
*对于任意*报警状态变化，系统应该触发数据库存储和MES上传操作
**验证: 需求 10.3**

### 属性 26: 状态内存维护
*对于任意*报警地址，系统应该在内存中维护其先前状态
**验证: 需求 10.4**

### 属性 27: PLC读取错误隔离
*对于任意*PLC读取操作失败，系统应该记录错误并继续处理下一个PLC
**验证: 需求 12.1**

### 属性 28: 连接错误指数退避
*对于任意*连接错误场景，系统的重连间隔应该符合指数退避规律
**验证: 需求 12.2**

### 属性 29: PLC离线标记和重试
*对于任意*PLC不可达场景，系统应该将其标记为离线并定期重试连接
**验证: 需求 12.3**

### 属性 30: 单点故障不终止系统
*对于任意*单个PLC操作失败，系统应该继续运行而不终止
**验证: 需求 12.4**

### 属性 31: 错误日志信息完整性
*对于任意*记录的错误，日志应该包含PLC标识符和错误详情
**验证: 需求 12.5**

