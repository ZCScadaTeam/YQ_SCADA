using System.Net.Sockets;
using System.Text;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Views.SystemConfig;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Communication;

/// <summary>
/// 三个螺丝枪 TCP 连接管理（工位1左/右、工位2），负责自动重连与条码下发。
/// </summary>
public sealed class ScrewGunTcpService : IDisposable
{
    private readonly AppLogger _logger;
    private readonly AutoPackageAppConfig _config;

    private readonly ScrewGunChannel _op10Left;
    private readonly ScrewGunChannel _op10Right;
    private readonly ScrewGunChannel _op20;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _maintainTask;
    private ScrewGunTcpSnapshot _lastSnapshot = new(false, false, false);
    private bool _lastDisabledLogged;

    public ScrewGunTcpService(
        [Inject(Name = "@ScrewGunTcp")] AppLogger logger,
        AutoPackageAppConfig config)
    {
        _logger = logger;
        _config = config;
        var sd = config.ScrewData;
        _op10Left = new ScrewGunChannel("工位1左枪", logger, sd.Op10LeftGunIp, sd.Op10LeftGunPort);
        _op10Right = new ScrewGunChannel("工位1右枪", logger, sd.Op10RightGunIp, sd.Op10RightGunPort);
        _op20 = new ScrewGunChannel("工位2枪", logger, sd.Op20GunIp, sd.Op20GunPort);
        _maintainTask = Task.Run(() => MaintainConnectionsLoopAsync(_cts.Token));
        _logger.Info("[螺丝枪TCP] 后台连接维护已启动");
    }

    public async Task<bool> SendBarcodeToOp10Async(string barcode, CancellationToken ct)
    {
        if (!IsScrewGunTcpEnabled())
        {
            _logger.Info("[螺丝枪TCP] 总开关关闭，本次不下发条码（工位1）");
            return true;
        }

        var payload = $"Code:{barcode}";
        var runtime = GetRuntimeConfig();

        var leftOk = true;
        var rightOk = true;

        if (IsOp10LeftGunEnabled())
        {
            _op10Left.UpdateEndpoint(runtime.Op10LeftGunIp, runtime.Op10LeftGunPort);
            leftOk = await _op10Left.SendWithAutoReconnectAsync(payload, runtime, ct);
        }

        if (IsOp10RightGunEnabled())
        {
            _op10Right.UpdateEndpoint(runtime.Op10RightGunIp, runtime.Op10RightGunPort);
            rightOk = await _op10Right.SendWithAutoReconnectAsync(payload, runtime, ct);
        }

        return leftOk && rightOk;
    }

    public Task<bool> SendBarcodeToOp20Async(string barcode, CancellationToken ct)
    {
        if (!IsScrewGunTcpEnabled())
        {
            _logger.Info("[螺丝枪TCP] 总开关关闭，本次不下发条码（工位2）");
            return Task.FromResult(true);
        }

        if (!IsOp20GunEnabled())
        {
            _logger.Info("[螺丝枪TCP] 工位2枪已关闭，本次不下发条码（工位2）");
            return Task.FromResult(true);
        }

        var runtime = GetRuntimeConfig();
        _op20.UpdateEndpoint(runtime.Op20GunIp, runtime.Op20GunPort);
        var payload = $"Code:{barcode}";
        return _op20.SendWithAutoReconnectAsync(payload, runtime, ct);
    }

    public ScrewGunTcpSnapshot GetSnapshot() =>
        new(
            _op10Left.IsConnected,
            _op10Right.IsConnected,
            _op20.IsConnected);

    public void Dispose()
    {
        _cts.Cancel();
        try
        {
            _maintainTask.Wait(1000);
        }
        catch
        {
            // ignore
        }
        _cts.Dispose();
        _op10Left.Dispose();
        _op10Right.Dispose();
        _op20.Dispose();
    }

    private bool IsScrewGunTcpEnabled() =>
        AppGlobal.CurSystemConfig?.ScrewGunTcpEnabled ?? true;

    private bool IsOp10LeftGunEnabled() =>
        AppGlobal.CurSystemConfig?.Op10LeftGunEnabled ?? true;

    private bool IsOp10RightGunEnabled() =>
        AppGlobal.CurSystemConfig?.Op10RightGunEnabled ?? true;

    private bool IsOp20GunEnabled() =>
        AppGlobal.CurSystemConfig?.Op20GunEnabled ?? true;

    private int GetReconnectIntervalMs()
    {
        var ms = AppGlobal.CurSystemConfig?.ScrewGunReconnectIntervalMs ?? 3000;
        return Math.Max(500, ms);
    }

    private async Task MaintainConnectionsLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (!IsScrewGunTcpEnabled())
                {
                    _op10Left.ForceDisconnect();
                    _op10Right.ForceDisconnect();
                    _op20.ForceDisconnect();
                    if (!_lastDisabledLogged)
                    {
                        _lastDisabledLogged = true;
                        _logger.Info(
                            $"[螺丝枪TCP] 后台维护已暂停：总开关启用={IsScrewGunTcpEnabled()}");
                    }

                    await Task.Delay(GetReconnectIntervalMs(), ct);
                    continue;
                }

                _lastDisabledLogged = false;
                var runtime = GetRuntimeConfig();
                if (IsOp10LeftGunEnabled())
                {
                    _op10Left.UpdateEndpoint(runtime.Op10LeftGunIp, runtime.Op10LeftGunPort);
                    await _op10Left.TryMaintainConnectedAsync(runtime, ct);
                }
                else
                {
                    _op10Left.ForceDisconnect();
                }

                if (IsOp10RightGunEnabled())
                {
                    _op10Right.UpdateEndpoint(runtime.Op10RightGunIp, runtime.Op10RightGunPort);
                    await _op10Right.TryMaintainConnectedAsync(runtime, ct);
                }
                else
                {
                    _op10Right.ForceDisconnect();
                }

                if (IsOp20GunEnabled())
                {
                    _op20.UpdateEndpoint(runtime.Op20GunIp, runtime.Op20GunPort);
                    await _op20.TryMaintainConnectedAsync(runtime, ct);
                }
                else
                {
                    _op20.ForceDisconnect();
                }

                // 状态变化时打一次日志，避免刷屏
                var snap = GetSnapshot();
                if (snap != _lastSnapshot)
                {
                    _lastSnapshot = snap;
                    _logger.Info(
                        $"[螺丝枪TCP] 连接状态：工位1左={(snap.Op10LeftConnected ? "已连接" : "未连接")}，" +
                        $"工位1右={(snap.Op10RightConnected ? "已连接" : "未连接")}，" +
                        $"工位2={(snap.Op20Connected ? "已连接" : "未连接")}");
                }

                await Task.Delay(GetReconnectIntervalMs(), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Warn($"[螺丝枪TCP] 后台重连循环异常: {ex.Message}");
                await Task.Delay(1000, ct);
            }
        }
    }

    private sealed class ScrewGunChannel : IDisposable
    {
        private readonly string _name;
        private readonly AppLogger _logger;
        private string _ip;
        private int _port;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private TcpClient? _client;
        private bool _isConnected;

        public bool IsConnected => _isConnected;

        public ScrewGunChannel(string name, AppLogger logger, string ip, int port)
        {
            _name = name;
            _logger = logger;
            _ip = ip;
            _port = port;
        }

        public void UpdateEndpoint(string ip, int port)
        {
            if (string.Equals(_ip, ip, StringComparison.OrdinalIgnoreCase) && _port == port)
            {
                return;
            }

            _ip = ip;
            _port = port;
            Disconnect();
            _logger.Info($"[螺丝枪TCP] {_name} 连接目标更新为 {_ip}:{_port}");
        }

        public async Task<bool> SendWithAutoReconnectAsync(
            string payload,
            ScrewGunRuntimeConfig cfg,
            CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            try
            {
                var sendTimeoutMs = Math.Max(200, cfg.GunTcpSendTimeoutMs);
                if (!await EnsureConnectedAsync(cfg, ct))
                {
                    return false;
                }

                if (await TrySendOnceAsync(payload, sendTimeoutMs, ct))
                {
                    return true;
                }

                // 失败后执行一次重连再重试
                Disconnect();
                await Task.Delay(Math.Max(50, cfg.GunTcpReconnectDelayMs), ct);
                if (!await EnsureConnectedAsync(cfg, ct))
                {
                    return false;
                }

                return await TrySendOnceAsync(payload, sendTimeoutMs, ct);
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task<bool> TryMaintainConnectedAsync(ScrewGunRuntimeConfig cfg, CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            try
            {
                return await EnsureConnectedAsync(cfg, ct);
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task<bool> EnsureConnectedAsync(ScrewGunRuntimeConfig cfg, CancellationToken ct)
        {
            if (_client is { Connected: true })
            {
                return true;
            }

            Disconnect();
            var timeoutMs = Math.Max(200, cfg.GunTcpConnectTimeoutMs);
            var client = new TcpClient();
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(timeoutMs);
                await client.ConnectAsync(_ip, _port, cts.Token);
                _client = client;
                _isConnected = true;
                _logger.Info($"[螺丝枪TCP] {_name} 已连接 {_ip}:{_port}");
                return true;
            }
            catch (Exception ex)
            {
                client.Dispose();
                _isConnected = false;
                _logger.Warn($"[螺丝枪TCP] {_name} 连接失败 {_ip}:{_port} - {ex.Message}");
                return false;
            }
        }

        private async Task<bool> TrySendOnceAsync(string payload, int sendTimeoutMs, CancellationToken ct)
        {
            try
            {
                if (_client is null || !_client.Connected)
                {
                    return false;
                }

                var bytes = Encoding.ASCII.GetBytes(payload);
                var stream = _client.GetStream();
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(sendTimeoutMs);
                await stream.WriteAsync(bytes, cts.Token);
                await stream.FlushAsync(cts.Token);
                _logger.Info($"[螺丝枪TCP] {_name} 发送成功: {payload}");
                return true;
            }
            catch (Exception ex)
            {
                _isConnected = false;
                _logger.Warn($"[螺丝枪TCP] {_name} 发送失败: {ex.Message}");
                return false;
            }
        }

        private void Disconnect()
        {
            try
            {
                _client?.Close();
                _client?.Dispose();
            }
            catch
            {
                // ignore
            }
            finally
            {
                _client = null;
                _isConnected = false;
            }
        }

        public void Dispose()
        {
            _gate.Dispose();
            Disconnect();
        }

        public void ForceDisconnect() => Disconnect();
    }

    private ScrewGunRuntimeConfig GetRuntimeConfig()
    {
        var sd = _config.ScrewData;
        var sys = AppGlobal.CurSystemConfig;
        return new ScrewGunRuntimeConfig(
            sys?.Op10LeftGunIp ?? sd.Op10LeftGunIp,
            sys?.Op10LeftGunPort > 0 ? sys.Op10LeftGunPort : sd.Op10LeftGunPort,
            sys?.Op10RightGunIp ?? sd.Op10RightGunIp,
            sys?.Op10RightGunPort > 0 ? sys.Op10RightGunPort : sd.Op10RightGunPort,
            sys?.Op20GunIp ?? sd.Op20GunIp,
            sys?.Op20GunPort > 0 ? sys.Op20GunPort : sd.Op20GunPort,
            sys?.GunTcpConnectTimeoutMs > 0 ? sys.GunTcpConnectTimeoutMs : sd.GunTcpConnectTimeoutMs,
            sys?.GunTcpSendTimeoutMs > 0 ? sys.GunTcpSendTimeoutMs : sd.GunTcpSendTimeoutMs,
            sd.GunTcpReconnectDelayMs);
    }
}

public sealed record ScrewGunTcpSnapshot(
    bool Op10LeftConnected,
    bool Op10RightConnected,
    bool Op20Connected);

public sealed record ScrewGunRuntimeConfig(
    string Op10LeftGunIp,
    int Op10LeftGunPort,
    string Op10RightGunIp,
    int Op10RightGunPort,
    string Op20GunIp,
    int Op20GunPort,
    int GunTcpConnectTimeoutMs,
    int GunTcpSendTimeoutMs,
    int GunTcpReconnectDelayMs);
