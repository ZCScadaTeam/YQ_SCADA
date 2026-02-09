# 数据模型

此目录包含数据采集平台的所有数据模型。

## 数据库模型

### AlarmRecord (报警记录)
存储所有报警的激活和解除记录。

**字段：**
- Id: 主键
- PlcName: PLC名称
- PlcIpAddress: PLC IP地址
- AlarmAddress: 报警地址
- AlarmCode: 报警代码
- AlarmDescription: 报警描述
- AlarmLevel: 报警级别
- AlarmCategory: 报警类别
- IsActive: 是否激活
- ActivationTime: 激活时间
- DeactivationTime: 解除时间
- Duration: 持续时间（秒）
- IsSyncedToMes: 是否已同步到MES
- MesSyncTime: MES同步时间
- MesSyncRetries: MES同步重试次数
- CreateTime: 创建时间
- UpdateTime: 更新时间

### PlcStatusRecord (设备状态记录)
存储PLC设备的运行状态快照。

**字段：**
- Id: 主键
- PlcName: PLC名称
- PlcIpAddress: PLC IP地址
- IsOnline: 是否在线
- LastCommunicationTime: 最后通信时间
- ActiveAlarmCount: 活动报警数量
- StatusData: 状态数据（JSON格式）
- RecordTime: 记录时间

### AlarmStateCache (报警状态缓存)
内存中的报警状态缓存，用于检测状态变化。

**字段：**
- Key: 主键（PlcName_Address）
- PlcName: PLC名称
- Address: 报警地址
- IsActive: 是否激活
- LastChangeTime: 最后变化时间
- UpdateTime: 更新时间

## 内存数据结构

### AlarmDefinition (报警定义)
从Excel配置文件加载的报警定义。

### SiemensAddress (西门子地址)
解析后的PLC地址结构。

### AlarmChange (报警变化)
检测到的报警状态变化。

### BatchReadRequest (批量读取请求)
批量读取优化后的请求结构。

### AlarmUploadRequest (报警上传请求)
MES上传队列中的请求。
