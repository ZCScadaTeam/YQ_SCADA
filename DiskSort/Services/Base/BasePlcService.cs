using System.Runtime.CompilerServices;
using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Dialogs;
using Dm.util;
using HslCommunication;
using HslCommunication.Core;
using INET.Tools;
using Ursa.Controls;
using ZC;
using ZC.DataProcess;
using ZC.Enums;
using ZC.HttpServer;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Base;

[HttpApiController("/plc")]
public abstract partial class BasePlcService<TPlcStruct> : PlcServiceTcpBase, IBasePlcService<TPlcStruct>, IDisposable
    where TPlcStruct : class, new()
{
    protected readonly AppConfig _appConfig;

    [ObservableProperty] private DeviceStateViewModel _deviceStateViewModel;

    [ObservableProperty] protected string? _statusText = "未连接";

    // 用于跟踪上一次的连接状态
    private bool _lastConnectionState = true;
    
    // 用于跟踪当前显示的断开连接对话框
    private Window? _disconnectDialog = null;

    // 泛型PLC数据结构
    public TPlcStruct PlcStruct { get; set; } = new();

    // 隐藏接口属性
    object IBasePlcService.PlcStruct => PlcStruct;

    // 抽象属性，由子类实现
    public abstract int HeadCount { get; }
    public abstract string ServiceName { get; }

    protected BasePlcService(
        DeviceStateViewModel devStateViewModel,
        [Inject(Name = "@PLC")] AppLogger logger,
        [Inject] AppConfig appConfig) : base(logger, appConfig)
    {
        _appConfig = appConfig;
        _deviceStateViewModel = devStateViewModel;
    }

    protected override ValueTask<Result> OnDestroy(object? context = null, CancellationToken ctk = default)
    {
        Logger?.Debug($"释放{ServiceName} PLC连接");
        
        // 清理对话框
        if (_disconnectDialog != null)
        {
            var dialogToClose = _disconnectDialog;
            _disconnectDialog = null;
            try
            {
                Dispatcher.UIThread.Post(() => dialogToClose?.Close());
            }
            catch (Exception ex)
            {
                Logger.Error($"清理PLC断开弹窗失败: {ex.Message}");
            }
        }
        
        Plc?.ConnectClose();
        return base.OnDestroy(context, ctk);
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        var heartbeatAddress = PlcWriteAddr.HeartToPLC;
        short heartbeatValue = 1;
        OperateResult<byte[]> readResult;
        byte[] dataBytes;
        
        try
        {
            Logger.Debug($"[{ServiceName}] Main方法开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            
            // UI线程安全设置初始状态（使用Post避免死锁）
            Logger.Debug($"[{ServiceName}] 准备设置初始状态");
            Dispatcher.UIThread.Post(() => 
            {
                Logger.Debug($"[{ServiceName}] 在UI线程设置状态，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                DeviceStateViewModel.DeviceStatus = "未连接";
            });
            Logger.Debug($"[{ServiceName}] 初始状态设置完成");
        }
        catch (Exception ex)
        {
            Logger.Error(ex, $"[{ServiceName}] Main方法初始化失败");
            throw;
        }

        while (cts.IsCancellationRequested == false)
        {
            if (IsConnected == false)
            {
                var result = Plc.ConnectServer();
                IsConnected =result. IsSuccess;
                Plc.IsConnected = IsConnected;
                if (IsConnected)
                {       
                    //表示重连上了
                    // UI线程安全设置状态
                    Dispatcher.UIThread.Post(() => 
                        DeviceStateViewModel.DeviceStatus = "已连接");
                    
                    // 连接成功，关闭可能存在的弹窗
                    if (_disconnectDialog != null)
                    {
                        var dialogToClose = _disconnectDialog;
                        _disconnectDialog = null;
                        Dispatcher.UIThread.Post(() =>
                        {
                            try
                            {
                                dialogToClose?.Close();
                            }
                            catch (Exception ex)
                            {
                                Logger.Error($"关闭PLC断开弹窗失败: {ex.Message}");
                            }
                        });
                    }
                    _lastConnectionState = true;
                }
                else
                {
                    Logger.Error($"PLC未连接:{result.Message} IP:[{Plc.IpAddress}] Port:[{Plc.Port}]");
                }
            }

            if (IsConnected == false)
            {
                // UI线程安全设置状态
                Dispatcher.UIThread.Post(() => 
                    DeviceStateViewModel.DeviceStatus = "未连接");
                
                // 只在状态从"已连接"变为"未连接"时弹窗
                if (_lastConnectionState == true && _disconnectDialog == null)
                {
                    _lastConnectionState = false;
                    
                    // 在UI线程上异步显示弹窗，不阻塞主循环
                    _ = Dispatcher.UIThread.InvokeAsync(async () =>
                    {
                        try
                        {
                            var message = $"{ServiceName} PLC连接断开！\n\nIP: {Plc.IpAddress}\nPort: {Plc.Port}\n\n系统正在尝试重新连接...";
                            var vm = new PlcDisconnectDialogViewModel(message);
                            var dialog = new PlcDisconnectDialog
                            {
                                DataContext = vm
                            };
                            
                            // 设置关闭动作
                            vm.CloseAction = () => 
                            {
                                dialog.Close();
                                _disconnectDialog = null;
                            };
                            
                            // 保存对话框引用，以便自动关闭
                            _disconnectDialog = dialog;
                            
                            // 获取主窗口
                            var mainWindow = Avalonia.Application.Current?.ApplicationLifetime is 
                                Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                                ? desktop.MainWindow
                                : null;
                            
                            if (mainWindow != null)
                            {
                                await dialog.ShowDialog(mainWindow);
                                // 对话框关闭后，确保清除引用
                                _disconnectDialog = null;
                            }
                            else
                            {
                                Logger.Warn("无法获取主窗口，弹窗显示失败");
                                _disconnectDialog = null;
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Error($"显示PLC断开弹窗失败: {ex.Message}");
                            _disconnectDialog = null;
                        }
                    });
                }
                
                goto DisConnectSleep;
            }

            CycleStartTime = DateTime.Now;

            // 读取PLC数据 - 由子类实现具体逻辑
            readResult = await ReadPlcData();
            IsConnected = readResult.IsSuccess;
            if (readResult.IsSuccess == false)
            {
                Logger.Error($"读取{ServiceName} PLC数据失败！{readResult.ErrorCode}:{readResult.Message}");
                goto ErrorSleep;
            }

            // 处理PLC数据 - 由子类实现
            await ProcessPlcData(readResult.Content);

            heartbeatValue = (short)((heartbeatValue == 1)?0:1);
            var writeResult = Plc.Write(heartbeatAddress, heartbeatValue);
            if (writeResult.IsSuccess == false)
            {
                Logger.Error("心跳写入失败 ADDR={heartbeatAddress} {Code}:{Msg}",
                    heartbeatAddress, writeResult.ErrorCode, writeResult.Message);
                goto ErrorSleep;
            }

            CycleTotalTime = DateTime.Now - CycleStartTime;
            InternalCycleTaskCompletionSource?.TrySetResult();
            unchecked
            {
                CycleId++;
                // UI线程安全设置状态文本
                Dispatcher.UIThread.Post(() => StatusText = "连接正常");
            }

            var sleepTime = _appConfig.PlcCycleTime - CycleTotalTime.TotalMilliseconds;
            if (sleepTime > 0)
                await Task.Delay((int)sleepTime);
            continue;

            ErrorSleep:
            await Task.Delay(_appConfig.PlcErrorSleepTimeMs);
            DisConnectSleep:
            await Task.Delay(_appConfig.PlcDisConnectSleepTimeMs);
        }
    }

    // 抽象方法，由子类实现
    protected abstract Task<OperateResult<byte[]>> ReadPlcData();
    protected abstract Task ProcessPlcData(byte[] dataBytes);
    
    /// <summary>
    /// 实现IBasePlcService接口的WaitNextCycleAsync方法
    /// </summary>
    /// <returns></returns>
    public Task WaitNextCycleAsync()
    {
        return base.WaitNextCycleAsync(2, 50); // 使用默认参数调用基类方法
    }

    public Task WriteSubCountAsync(short count)
    {
        return Plc.WriteAsync(PlcWriteAddr.SubCount, count);
    }
    
    public Task WriteMasterRecycleAsync(short num)
    {
        return Plc.WriteAsync(PlcWriteAddr.MasterRecycle, num);
    }
    
    public Task WriteMasterCountAsync(short count)
    {

        return Plc.WriteAsync(PlcWriteAddr.MasterCount, count);
    }
    
    public List<bool> ReadAlarm()
    {

        string alarmAddr = "300";
       var r =  Plc.Read(alarmAddr,1);
        OperateResult<byte[]> result2 =  Plc.Read(alarmAddr, (ushort)6);
        var result2Content = result2.Content;
        var asSpan = result2Content.AsSpan();
        ByteFormatUtils.Format(ref asSpan, ByteFormat.BigEndian,2);
        var list = new List<bool>();
        for (var i = 0; i < (12*8); i++)
        {
            var byteI = i / 8;
            var bitI = i % 8;
            var value = BitUtils.GetBit(result2Content[byteI], bitI);
            list.Add(value);
        }
        
         // OperateResult<bool[]> result =  Plc.ReadBool(alarmAddr, (ushort)81);
        return list;
    }

    public Task WriteAllowStartAsync()
    {
        if (!IsPlcConnected())
        {
            throw new Exception("PLC未连接,禁止启动");
        }

        return Plc.WriteAsync(PlcWriteAddr.AllowStart, (short)1);
    }
    
    public Task WritePartNoAsync(short count)
    {
        if (!IsPlcConnected())
        {
            throw new Exception("PLC未连接,禁止切换型号");
        }

        return Plc.WriteAsync(PlcWriteAddr.PlcPartNo, count);
    }
    
    public Task WriteFloatAsync(string addr,float count)
    {
        if (!IsPlcConnected())
        {
            throw new Exception("PLC未连接,禁止切换型号");
        }
        return Plc.WriteAsync(addr, count);
    }
    
    
    public Task WriteWorkParamArrAsync(string addr,float[] arr)
    {
        if (!IsPlcConnected())
        {
            throw new Exception("PLC未连接,禁止切换型号");
        }
        
        return Plc.WriteAsync(addr, arr);
    }
    
    /// <summary>
    /// 检查PLC是否连接（兼容不同PLC类型）
    /// </summary>
    private bool IsPlcConnected()
    {
        // IPlcClient没有IsConnected属性，通过IsSocketError判断
        return !Plc.IsConnected;
    }
    
    public void Dispose()
    {
        Plc?.Dispose();
    }
}