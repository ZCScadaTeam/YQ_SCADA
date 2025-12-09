# 启动所有测试模拟器
# 使用方法: .\start-all.ps1

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  自动收包机 - 本地测试环境启动脚本" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$ErrorActionPreference = "Stop"

# 检查是否在正确的目录
if (-not (Test-Path "start-all.ps1")) {
    Write-Host "错误: 请在 TestSimulators 目录下运行此脚本" -ForegroundColor Red
    exit 1
}

# 创建日志目录
$logDir = "logs"
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir | Out-Null
}

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"

Write-Host "[1/5] 启动 AutoPLC 模拟器 (端口 10102)..." -ForegroundColor Green
Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-Command",
    "Write-Host 'AutoPLC 模拟器 - 端口 10102' -ForegroundColor Yellow; " +
    "Write-Host '提示: 此窗口模拟自动收包机PLC' -ForegroundColor Gray; " +
    "Write-Host ''; " +
    "cd PLCSimulator; " +
    "if (Test-Path 'PLCSimulator.csproj') { dotnet run -- --port 10102 --name AutoPLC } " +
    "else { Write-Host '警告: PLCSimulator项目未创建，请参考文档创建' -ForegroundColor Yellow; Read-Host '按回车关闭' }"
)

Start-Sleep -Seconds 1

Write-Host "[2/5] 启动 WePLC 模拟器 (端口 10103)..." -ForegroundColor Green
Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-Command",
    "Write-Host 'WePLC 模拟器 - 端口 10103' -ForegroundColor Yellow; " +
    "Write-Host '提示: 此窗口模拟WE包装线PLC' -ForegroundColor Gray; " +
    "Write-Host ''; " +
    "cd PLCSimulator; " +
    "if (Test-Path 'PLCSimulator.csproj') { dotnet run -- --port 10103 --name WePLC } " +
    "else { Write-Host '警告: PLCSimulator项目未创建，请参考文档创建' -ForegroundColor Yellow; Read-Host '按回车关闭' }"
)

Start-Sleep -Seconds 1

Write-Host "[3/5] 启动 RFID 模拟器 (端口 10502, 10503)..." -ForegroundColor Green
Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-Command",
    "Write-Host 'RFID1 模拟器 - 端口 10502' -ForegroundColor Yellow; " +
    "Write-Host '提示: 此窗口模拟RFID读写器1' -ForegroundColor Gray; " +
    "Write-Host ''; " +
    "cd RFIDSimulator; " +
    "if (Test-Path 'rfid_simulator.py') { python rfid_simulator.py --port 10502 --name RFID1 } " +
    "else { Write-Host '警告: RFID模拟器脚本未创建，请参考文档创建' -ForegroundColor Yellow; Read-Host '按回车关闭' }"
)

Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-Command",
    "Write-Host 'RFID2 模拟器 - 端口 10503' -ForegroundColor Yellow; " +
    "Write-Host '提示: 此窗口模拟RFID读写器2' -ForegroundColor Gray; " +
    "Write-Host ''; " +
    "cd RFIDSimulator; " +
    "if (Test-Path 'rfid_simulator.py') { python rfid_simulator.py --port 10503 --name RFID2 } " +
    "else { Write-Host '警告: RFID模拟器脚本未创建，请参考文档创建' -ForegroundColor Yellow; Read-Host '按回车关闭' }"
)

Start-Sleep -Seconds 1

Write-Host "[4/5] 启动扫码器模拟器 (端口 10104)..." -ForegroundColor Green
Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-Command",
    "Write-Host '扫码器模拟器 - 端口 10104' -ForegroundColor Yellow; " +
    "Write-Host '提示: 在此窗口输入条码并按回车发送' -ForegroundColor Gray; " +
    "Write-Host ''; " +
    "cd ScannerSimulator; " +
    "if (Test-Path 'ScannerSimulator.csproj') { dotnet run } " +
    "else { Write-Host '警告: ScannerSimulator项目未创建，请参考文档创建' -ForegroundColor Yellow; Read-Host '按回车关闭' }"
)

Start-Sleep -Seconds 1

Write-Host "[5/5] 启动 MES 服务模拟器 (端口 8022)..." -ForegroundColor Green
Start-Process powershell -ArgumentList @(
    "-NoExit",
    "-Command",
    "Write-Host 'MES 服务模拟器 - 端口 8022' -ForegroundColor Yellow; " +
    "Write-Host '提示: 此窗口模拟MES系统HTTP接口' -ForegroundColor Gray; " +
    "Write-Host ''; " +
    "cd MESSimulator; " +
    "if (Test-Path 'MESSimulator.csproj') { dotnet run } " +
    "else { Write-Host '警告: MESSimulator项目未创建，请参考文档创建' -ForegroundColor Yellow; Read-Host '按回车关闭' }"
)

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  所有模拟器已启动！" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "端口分配:" -ForegroundColor Yellow
Write-Host "  - AutoPLC:    127.0.0.1:10102" -ForegroundColor White
Write-Host "  - WePLC:      127.0.0.1:10103" -ForegroundColor White
Write-Host "  - RFID1:      127.0.0.1:10502" -ForegroundColor White
Write-Host "  - RFID2:      127.0.0.1:10503" -ForegroundColor White
Write-Host "  - Scanner:    127.0.0.1:10104" -ForegroundColor White
Write-Host "  - MES:        http://127.0.0.1:8022" -ForegroundColor White
Write-Host ""
Write-Host "提示:" -ForegroundColor Yellow
Write-Host "  1. 确保使用 AutoPackageConfig.LocalTest.json 配置文件" -ForegroundColor Gray
Write-Host "  2. 在扫码器窗口输入条码进行测试" -ForegroundColor Gray
Write-Host "  3. 关闭所有模拟器窗口即可停止测试环境" -ForegroundColor Gray
Write-Host ""
Write-Host "按任意键启动主应用..." -ForegroundColor Cyan
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

# 启动主应用
Write-Host ""
Write-Host "启动自动收包机应用..." -ForegroundColor Green
Set-Location ..
$env:APP_ENVIRONMENT = "LocalTest"
dotnet run
