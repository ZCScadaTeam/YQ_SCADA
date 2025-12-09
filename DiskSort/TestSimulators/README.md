# 测试模拟器

本目录包含用于本地测试的设备模拟器。

## 目录结构

```
TestSimulators/
├── PLCSimulator/          # PLC模拟器（S7协议）
├── RFIDSimulator/         # RFID模拟器（Modbus TCP）
├── ScannerSimulator/      # 扫码器模拟器（TCP）
├── MESSimulator/          # MES服务模拟器（HTTP API）
└── start-all.ps1          # 一键启动所有模拟器（Windows）
```

## 快速开始

### Windows

```powershell
cd TestSimulators
.\start-all.ps1
```

### 手动启动

```bash
# 1. PLC模拟器
cd PLCSimulator
dotnet run -- --port 10102 --name AutoPLC

# 2. RFID模拟器
cd RFIDSimulator
python rfid_simulator.py --port 10502

# 3. 扫码器模拟器
cd ScannerSimulator
dotnet run

# 4. MES模拟器
cd MESSimulator
dotnet run
```

## 使用说明

详细使用说明请参考：`../本地测试环境配置指南.md`
