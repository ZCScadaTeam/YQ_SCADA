@echo off
echo 正在删除旧数据库文件...
del /f /q "DiskSort\bin\Debug\net8.0\win-x64\DataCollection.db" 2>nul
echo 旧数据库已删除，请重新启动程序
pause
