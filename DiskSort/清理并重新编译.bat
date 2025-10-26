@echo off
chcp 65001 >nul
echo ============================================
echo    应用图标更新工具
echo ============================================
echo.

echo [1/5] 检查应用程序是否正在运行...
tasklist /FI "IMAGENAME eq DiskSortMachine.APP.exe" 2>NUL | find /I /N "DiskSortMachine.APP.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo ⚠️  检测到程序正在运行，正在关闭...
    taskkill /F /IM DiskSortMachine.APP.exe >nul 2>&1
    timeout /t 2 >nul
)
echo ✓ 应用程序已关闭

echo.
echo [2/5] 清理编译输出...
if exist bin rd /s /q bin
if exist obj rd /s /q obj
echo ✓ 编译输出已清理

echo.
echo [3/5] 重新编译项目...
dotnet clean >nul 2>&1
dotnet build --configuration Debug >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo ✓ 项目编译成功
) else (
    echo ❌ 项目编译失败，请检查错误
    pause
    exit /b 1
)

echo.
echo [4/5] 清理 Windows 图标缓存...
del /a /q /f "%LocalAppData%\IconCache.db" >nul 2>&1
del /a /q /f "%LocalAppData%\Microsoft\Windows\Explorer\*.db" >nul 2>&1
echo ✓ 图标缓存已清理

echo.
echo [5/5] 重启资源管理器...
taskkill /f /im explorer.exe >nul 2>&1
start explorer.exe
timeout /t 1 >nul
echo ✓ 资源管理器已重启

echo.
echo ============================================
echo    ✓ 完成！新图标应该已经生效
echo ============================================
echo.
echo 提示: 如果图标还是没有更新，请尝试：
echo   1. 重启电脑
echo   2. 检查 Assets\kpd_logo.ico 是否是正确的图标文件
echo.
pause

