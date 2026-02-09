@echo off
chcp 65001 >nul
echo.
echo ========================================
echo   报警配置Excel文件生成工具
echo ========================================
echo.
echo 正在启动PowerShell脚本...
echo.

powershell -ExecutionPolicy Bypass -File "%~dp0GenerateExcelFiles.ps1"

echo.
pause
