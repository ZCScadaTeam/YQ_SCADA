using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using AppZC.OP110.Models.Cfg;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using HslCommunication;
using HslCommunication.Core;
using INET.Tools;
using ZC;
using ZC.HttpServer;
using ZC.IOC;

namespace DiskSortMachine.APP.Serives.Base;

[HttpApiController("/plc")]
public abstract partial class BasePlcService<TPlcStruct> : PlcServiceTcpBase, IBasePlcService<TPlcStruct>, IDisposable
    where TPlcStruct : class, new()
{
    protected readonly AppConfig _appConfig;

    [ObservableProperty] private DeviceStateViewModel _deviceStateViewModel;

    [ObservableProperty] protected string? _statusText = "未连接";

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
        Plc?.ConnectClose();
        return base.OnDestroy(context, ctk);
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        var heartbeatAddress = PlcWriteAddr.HeartToPLC;
        short heartbeatValue = 1;
        OperateResult<byte[]> readResult;
        byte[] dataBytes;
        DeviceStateViewModel.DeviceStatus = "未连接";

        while (cts.IsCancellationRequested == false)
        {
            if (IsConnected == false)
            {
                var result = Plc.ConnectServer();
                IsConnected =result. IsSuccess;
                if (IsConnected)
                {
                    //表示重连上了
                    DeviceStateViewModel.DeviceStatus = "已连接";
                }
                else
                {
                    Logger.Error($"PLC未连接:{result.Message} IP:[{Plc.IpAddress}] Port:[{Plc.Port}]");
                }
            }

            if (IsConnected == false)
            {
                DeviceStateViewModel.DeviceStatus = "未连接";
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
                StatusText = "连接正常";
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

    public Task WriteSubCountAsync(int count)
    {
        return Plc.WriteAsync(PlcWriteAddr.SubCount, count);
    }
    
    public Task WriteMasterRecycleAsync(short num)
    {
        return Plc.WriteAsync(PlcWriteAddr.MasterRecycle, num);
    }
    
    public Task WriteMasterCountAsync(int count)
    {

        return Plc.WriteAsync(PlcWriteAddr.MasterCount, count);
    }
    
    public Task WriteAllowStartAsync()
    {
        if (Plc.IsConnected == false)
        {
            throw new Exception("PLC未连接,禁止启动");
        }

        return Plc.WriteAsync(PlcWriteAddr.AllowStart, (short)1);
    }
    
    public Task WritePartNoAsync(short count)
    {
        if (Plc.IsConnected == false)
        {
            throw new Exception("PLC未连接,禁止切换型号");
        }

        return Plc.WriteAsync(PlcWriteAddr.PlcPartNo, count);
    }
    
    public Task WriteFloatAsync(string addr,float count)
    {
        if (Plc.IsConnected == false)
        {
            throw new Exception("PLC未连接,禁止切换型号");
        }

        Plc.DataFormat = DataFormat.CDAB;
        return Plc.WriteAsync(addr, count);
    }
    
    
    public Task WriteWorkParamArrAsync(string addr,float[] arr)
    {
        if (Plc.IsConnected == false)
        {
            throw new Exception("PLC未连接,禁止切换型号");
        }

        Plc.DataFormat = DataFormat.CDAB;
        return Plc.WriteAsync(addr, arr);
    }
    
    public void Dispose()
    {
        Plc?.Dispose();
    }
}