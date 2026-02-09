# Excel配置文件生成脚本
# 用于快速生成标准格式的报警配置Excel文件

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  报警配置Excel文件生成工具" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# 获取脚本所在目录
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $scriptDir))

Write-Host "项目根目录: $projectRoot" -ForegroundColor Gray
Write-Host "配置文件目录: $scriptDir" -ForegroundColor Gray
Write-Host ""

# 检查CSV模板是否存在
$csvTemplate = Join-Path $scriptDir "报警配置模板.csv"
if (-not (Test-Path $csvTemplate)) {
    Write-Host "错误: 找不到CSV模板文件" -ForegroundColor Red
    Write-Host "路径: $csvTemplate" -ForegroundColor Red
    exit 1
}

Write-Host "✓ 找到CSV模板文件" -ForegroundColor Green

# 定义PLC列表
$plcList = @(
    "立库1", "立库2", "立库3", "立库4", "立库5",
    "立库6", "立库7", "立库8", "立库9", "立库10"
)

Write-Host ""
Write-Host "准备生成 $($plcList.Count) 个PLC的配置文件..." -ForegroundColor Yellow
Write-Host ""

# 检查是否安装了ImportExcel模块
if (-not (Get-Module -ListAvailable -Name ImportExcel)) {
    Write-Host "正在安装 ImportExcel 模块..." -ForegroundColor Yellow
    Install-Module -Name ImportExcel -Scope CurrentUser -Force
    Write-Host "✓ ImportExcel 模块安装完成" -ForegroundColor Green
}

Import-Module ImportExcel

# 读取CSV模板
$csvData = Import-Csv -Path $csvTemplate -Encoding UTF8

# 为每个PLC生成Excel文件
foreach ($plcName in $plcList) {
    $excelPath = Join-Path $scriptDir "$plcName`报警配置.xlsx"
    
    try {
        # 导出到Excel
        $csvData | Export-Excel -Path $excelPath `
            -WorksheetName "报警配置" `
            -AutoSize `
            -TableName "报警表" `
            -TableStyle Medium2 `
            -FreezeTopRow `
            -BoldTopRow
        
        Write-Host "✓ 已生成: $plcName`报警配置.xlsx" -ForegroundColor Green
    }
    catch {
        Write-Host "✗ 生成失败: $plcName - $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  生成完成！" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "配置文件位置: $scriptDir" -ForegroundColor Yellow
Write-Host ""
Write-Host "下一步操作:" -ForegroundColor Yellow
Write-Host "  1. 根据实际PLC报警地址编辑Excel文件" -ForegroundColor Gray
Write-Host "  2. 在 PlcConfig.json 中配置对应的文件路径" -ForegroundColor Gray
Write-Host "  3. 启动应用程序，系统会自动加载配置" -ForegroundColor Gray
Write-Host ""
