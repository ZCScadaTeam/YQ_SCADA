using System.Net.Sockets;
using System.Text;
using DiskSortMachine.APP.Config;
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
    }

    public async Task<bool> SendBarcodeToOp10Async(string barcode, CancellationToken ct)
    {
        var payload = $"Code:{barcode}";
        var leftOk = await _op10Left.SendWithAutoReconnectAsync(payload, _config.ScrewData, ct);
        var rightOk = await _op10Right.SendWithAutoReconnectAsync(payload, _config.ScrewData, ct);
        return leftOk && rightOk;
    }

    public Task<bool> SendBarcodeToOp20Async(string barcode, CancellationToken ct)
    {
        var payload = $"Code:{barcode}";
        return _op20.SendWithAutoReconnectAsync(payload, _config.ScrewData, ct);
    }

    public ScrewGunTcpSnapshot GetSnapshot() =>
        new(
            _op10Left.IsConnected,
            _op10Right.IsConnected,
            _op20.IsConnected);

    public void Dispose()
    {
        _op10Left.Dispose();
        _op10Right.Dispose();
        _op20.Dispose();
    }

    private sealed class ScrewGunChannel : IDisposable
    {
        private readonly string _name;
        private readonly AppLogger _logger;
        private readonly string _ip;
        private readonly int _port;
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

        public async Task<bool> SendWithAutoReconnectAsync(
            string payload,
            ScrewDataConfig cfg,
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

        private async Task<bool> EnsureConnectedAsync(ScrewDataConfig cfg, CancellationToken ct)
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
    }
}

public sealed record ScrewGunTcpSnapshot(
    bool Op10LeftConnected,
    bool Op10RightConnected,
    bool Op20Connected);
