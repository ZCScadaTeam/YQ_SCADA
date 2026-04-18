using System.Text.Json;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services.Business.ScrewData;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.ScrewProcess;

/// <summary>
/// 三工位打螺丝与总成码的业务协调：以<strong>单一外观码</strong>为全流程主键，各工位先按码查询，存在则更新/加载，不存在则新增。
/// </summary>
public sealed class ScrewProcessCoordinator
{
    private readonly ProductAssemblyRecordService _recordService;
    private readonly AutoPackageAppConfig _appConfig;
    private readonly AppLogger _logger;
    private readonly object _gate = new();

    private long? _activeRecordId;
    private string? _partNumber;
    private string? _appearanceBarcode;

    private readonly List<ScrewShotData> _op1Left = [];
    private readonly List<ScrewShotData> _op1Right = [];
    private readonly List<ScrewShotData> _op2 = [];

    private float? _lastOp3InitialPull;
    private float? _lastOp3FinalPull;
    private string? _lastAssemblyBarcode;
    private long? _lastCompletedRecordId;
    private bool _op1StationCompleted;
    private bool _op2StationCompleted;
    private bool _op3StationCompleted;

    /// <summary>各工位最近一次 PLC 扫码流程结果（null=尚未在本会话扫码）。</summary>
    private bool? _op1LastBarcodeOk;
    private string? _op1LastBarcodeText;

    private bool? _op2LastBarcodeOk;
    private string? _op2LastBarcodeText;
    private bool? _op3LastBarcodeOk;
    private string? _op3LastBarcodeText;

    /// <summary>总成完成时刷新汇总表</summary>
    public event Action? SummaryNeedsRefresh;

    public ScrewProcessCoordinator(
        ProductAssemblyRecordService recordService,
        AutoPackageAppConfig appConfig,
        [Inject(Name = nameof(ScrewProcessCoordinator))] AppLogger logger)
    {
        _recordService = recordService;
        _appConfig = appConfig;
        _logger = logger;
    }

    private ScrewDataConfig Cfg => _appConfig.ScrewData;

    /// <summary>各工位扫码统一入口（PLC 读到的为同一外观码）</summary>
    public void OnAppearanceBarcodeRead(string? barcode, string? partName)
    {
        var key = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
        var part = string.IsNullOrWhiteSpace(partName) ? null : partName.Trim();

        if (string.IsNullOrEmpty(key))
        {
            _logger.Warn("[追溯] 外观码为空，忽略扫码");
            return;
        }

        lock (_gate)
        {
            var incomplete = GetIncompleteByAppearanceSync(key);
            if (incomplete != null)
            {
                _activeRecordId = incomplete.Id;
                _appearanceBarcode = key;
                HydrateFromRecord(incomplete);
                if (!string.IsNullOrEmpty(part))
                {
                    _partNumber = part;
                    incomplete.PartNumber = part;
                    UpdateSync(incomplete);
                }

                _logger.Info($"[追溯] 外观码已存在进行中记录 Id={incomplete.Id}，已加载；料号={_partNumber}");
                PersistFireForget();
                return;
            }

            var latest = GetLatestByAppearanceSync(key);
            if (latest != null && latest.CompletedAtUtc != null)
            {
                _logger.Warn(
                    $"[追溯] 外观码 {key} 已有完成记录 Id={latest.Id}，全流程一条不重复建档，本次扫码忽略");
                return;
            }

            ClearMemoryForNewRecordLocked();
            _appearanceBarcode = key;
            _partNumber = part;
            var row = new ProductAssemblyRecord
            {
                AppearanceBarcode = key,
                PartNumber = part,
            };
            _activeRecordId = InsertDraftSync(row);
            _logger.Info($"[追溯] 新建追溯记录 Id={_activeRecordId} 外观码={key}");
        }

        PersistFireForget();
    }

    /// <summary>各工位 PLC D6000=2 扫码流程结束：更新界面用条码显示（OK 显示条码内容；NG 显示 NG）。</summary>
    /// <param name="station">1、2 或 3</param>
    /// <param name="barcodeOk">外观码非空为 OK</param>
    public void OnStationBarcodeFlowFinished(int station, bool barcodeOk, string? barcode)
    {
        var text = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
        lock (_gate)
        {
            switch (station)
            {
                case 1:
                    _op1LastBarcodeOk = barcodeOk;
                    _op1LastBarcodeText = barcodeOk ? text : null;
                    break;
                case 2:
                    _op2LastBarcodeOk = barcodeOk;
                    _op2LastBarcodeText = barcodeOk ? text : null;
                    break;
                case 3:
                    _op3LastBarcodeOk = barcodeOk;
                    _op3LastBarcodeText = barcodeOk ? text : null;
                    break;
            }
        }
    }

    /// <summary>工位1：PLC 状态「请求上载」D6000=3 时调用</summary>
    public void MarkOp1StationCompleted()
    {
        SetStationCompletedFlag(1);
    }

    /// <summary>工位2：PLC 状态「请求上载」D6000=3 时调用</summary>
    public void MarkOp2StationCompleted()
    {
        SetStationCompletedFlag(2);
    }

    private void SetStationCompletedFlag(int station)
    {
        lock (_gate)
        {
            if (_activeRecordId is null)
            {
                _logger.Warn($"[追溯] 标记工位{station}完成时无活动记录，忽略");
                return;
            }

            var rec = GetByIdSync(_activeRecordId.Value);
            if (rec is null)
            {
                return;
            }

            if (station == 1)
            {
                if (!rec.Op1StationCompleted)
                {
                    rec.Op1StationCompleted = true;
                    UpdateSync(rec);
                    _logger.Info($"[追溯] 工位1 标记完成 Id={rec.Id}");
                }

                _op1StationCompleted = rec.Op1StationCompleted;
            }
            else if (station == 2)
            {
                if (!rec.Op2StationCompleted)
                {
                    rec.Op2StationCompleted = true;
                    UpdateSync(rec);
                    _logger.Info($"[追溯] 工位2 标记完成 Id={rec.Id}");
                }

                _op2StationCompleted = rec.Op2StationCompleted;
            }
        }
    }

    public void OnOp1ScrewData(string side, ScrewDataDto dto)
    {
        var hasActiveRecord = false;
        lock (_gate)
        {
            var list = side == "左" ? _op1Left : _op1Right;
            var max = side == "左" ? Cfg.Op10LeftScrewCount : Cfg.Op10RightScrewCount;
            if (list.Count >= max)
            {
                _logger.Warn($"[追溯] 工位1{side}侧已达到配方颗数 {max}，仍追加一条");
            }

            list.Add(MakeShot(list.Count + 1, dto));
            hasActiveRecord = _activeRecordId is not null;
        }

        if (hasActiveRecord)
        {
            PersistFireForget();
        }
        else
        {
            _logger.Warn("[追溯] 工位1螺丝数据无活动记录，仅更新实时表格不入库");
        }
    }

    public void OnOp2ScrewData(ScrewDataDto dto)
    {
        var hasActiveRecord = false;
        lock (_gate)
        {
            if (_op2.Count >= Cfg.Op20ScrewCount)
            {
                _logger.Warn($"[追溯] 工位2已达到配方颗数 {Cfg.Op20ScrewCount}，仍追加一条");
            }

            _op2.Add(MakeShot(_op2.Count + 1, dto));
            hasActiveRecord = _activeRecordId is not null;
        }

        if (hasActiveRecord)
        {
            PersistFireForget();
        }
        else
        {
            _logger.Warn("[追溯] 工位2螺丝数据无活动记录，仅更新实时表格不入库");
        }
    }

    public void OnOp30Upload(float initialPull, float finalPull)
    {
        lock (_gate)
        {
            _lastOp3InitialPull = initialPull;
            _lastOp3FinalPull = finalPull;
            _lastAssemblyBarcode = BuildAssemblyBarcode();

            if (_activeRecordId is null)
            {
                _logger.Warn("[追溯] 工位3上载时无活动记录，仅记录日志");
                return;
            }

            var rec = GetByIdSync(_activeRecordId.Value);
            if (rec is null)
            {
                return;
            }

            rec.Op3InitialPull = initialPull;
            rec.Op3FinalPull = finalPull;
            rec.Op3StationCompleted = true;
            _op3StationCompleted = true;
            rec.AssemblyBarcode = _lastAssemblyBarcode;
            rec.CompletedAtUtc = DateTime.UtcNow;
            UpdateSync(rec);

            _logger.Info(
                $"[追溯] 总成完成 Id={rec.Id} 外观码={rec.AppearanceBarcode} 总成码={rec.AssemblyBarcode} " +
                $"OP3拉力 初={initialPull:F3} 末={finalPull:F3}");

            _lastCompletedRecordId = rec.Id;
            _activeRecordId = null;
        }

        try
        {
            SummaryNeedsRefresh?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "[追溯] SummaryNeedsRefresh 事件异常");
        }
    }

    /// <summary>
    /// 工位3打印成功后，将“打印条码”绑定为总成码写回追溯（用于追溯与界面显示一致）。
    /// </summary>
    public void BindAssemblyBarcodeAfterPrint(string? printedBarcode)
    {
        var code = string.IsNullOrWhiteSpace(printedBarcode) ? null : printedBarcode.Trim();
        if (string.IsNullOrEmpty(code))
        {
            _logger.Warn("[追溯] 打印条码为空，跳过绑定总成码");
            return;
        }

        lock (_gate)
        {
            if (_lastCompletedRecordId is null)
            {
                _logger.Warn("[追溯] 绑定总成码失败：无最近完成记录Id");
                _lastAssemblyBarcode = code;
                return;
            }

            var rec = GetByIdSync(_lastCompletedRecordId.Value);
            if (rec is null)
            {
                _logger.Warn($"[追溯] 绑定总成码失败：记录不存在 Id={_lastCompletedRecordId}");
                _lastAssemblyBarcode = code;
                return;
            }

            rec.AssemblyBarcode = code;
            UpdateSync(rec);
            _lastAssemblyBarcode = code;
            _logger.Info($"[追溯] 已绑定打印条码为总成码 Id={rec.Id} 总成码={code}");
        }
    }

    public ProductionUiSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new ProductionUiSnapshot
            {
                PartNumber = _partNumber ?? "",
                AppearanceBarcode = _appearanceBarcode ?? "",
                Op1Left = PadRows(_op1Left, Cfg.Op10LeftScrewCount),
                Op1Right = PadRows(_op1Right, Cfg.Op10RightScrewCount),
                Op2 = PadRows(_op2, Cfg.Op20ScrewCount),
                Op3InitialPull = _lastOp3InitialPull,
                Op3FinalPull = _lastOp3FinalPull,
                AssemblyBarcode = _lastAssemblyBarcode ?? "",
                Op1StationCompleted = _op1StationCompleted,
                Op2StationCompleted = _op2StationCompleted,
                Op3StationCompleted = _op3StationCompleted,
                Op1LastBarcodeOk = _op1LastBarcodeOk,
                Op2LastBarcodeOk = _op2LastBarcodeOk,
                Op3LastBarcodeOk = _op3LastBarcodeOk,
                Op1LastBarcodeText = _op1LastBarcodeText ?? "",
                Op2LastBarcodeText = _op2LastBarcodeText ?? "",
                Op3LastBarcodeText = _op3LastBarcodeText ?? "",
            };
        }
    }

    private void HydrateFromRecord(ProductAssemblyRecord rec)
    {
        _op1Left.Clear();
        _op1Right.Clear();
        _op2.Clear();
        foreach (var x in DeserializeList(rec.Op1LeftScrewsJson))
        {
            _op1Left.Add(x);
        }

        foreach (var x in DeserializeList(rec.Op1RightScrewsJson))
        {
            _op1Right.Add(x);
        }

        foreach (var x in DeserializeList(rec.Op2ScrewsJson))
        {
            _op2.Add(x);
        }

        _partNumber = rec.PartNumber;
        _appearanceBarcode = rec.AppearanceBarcode;
        _op1StationCompleted = rec.Op1StationCompleted;
        _op2StationCompleted = rec.Op2StationCompleted;
        _op3StationCompleted = rec.Op3StationCompleted;
        _lastOp3InitialPull = null;
        _lastOp3FinalPull = null;
        _lastAssemblyBarcode = null;
        _op1LastBarcodeOk = null;
        _op2LastBarcodeOk = null;
        _op3LastBarcodeOk = null;
    }

    private static List<ScrewShotData> DeserializeList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<ScrewShotData>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void ClearMemoryForNewRecordLocked()
    {
        _op1Left.Clear();
        _op1Right.Clear();
        _op2.Clear();
        _partNumber = null;
        _appearanceBarcode = null;
        _lastOp3InitialPull = null;
        _lastOp3FinalPull = null;
        _lastAssemblyBarcode = null;
        _op1StationCompleted = false;
        _op2StationCompleted = false;
        _op3StationCompleted = false;
        _activeRecordId = null;
        _op1LastBarcodeOk = null;
        _op2LastBarcodeOk = null;
        _op3LastBarcodeOk = null;
        _op1LastBarcodeText = null;
        _op2LastBarcodeText = null;
        _op3LastBarcodeText = null;
    }

    private static ScrewShotData MakeShot(int index, ScrewDataDto dto) =>
        new()
        {
            Index = index,
            Torque = dto.TorqueValue ?? "",
            Angle = dto.LockAngle ?? "",
            Time = dto.CurrentTime ?? "",
        };

    private static IReadOnlyList<ScrewRowSnapshot> PadRows(IReadOnlyList<ScrewShotData> data, int recipeCount)
    {
        var rows = new List<ScrewRowSnapshot>(recipeCount);
        for (var i = 1; i <= recipeCount; i++)
        {
            ScrewShotData? shot = i <= data.Count ? data[i - 1] : null;
            rows.Add(
                shot is null
                    ? new ScrewRowSnapshot(i, "0", "0")
                    : new ScrewRowSnapshot(shot.Index, shot.Torque, shot.Angle));
        }

        return rows;
    }

    private static string BuildAssemblyBarcode() =>
        $"ZC{DateTime.Now:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}";

    private ProductAssemblyRecord? GetIncompleteByAppearanceSync(string key) =>
        _recordService.GetIncompleteByAppearanceBarcodeAsync(key).GetAwaiter().GetResult();

    private ProductAssemblyRecord? GetLatestByAppearanceSync(string key) =>
        _recordService.GetLatestByAppearanceBarcodeAsync(key).GetAwaiter().GetResult();

    private long InsertDraftSync(ProductAssemblyRecord row) =>
        _recordService.InsertDraftAsync(row).GetAwaiter().GetResult();

    private ProductAssemblyRecord? GetByIdSync(long id) =>
        _recordService.GetByIdAsync(id).GetAwaiter().GetResult();

    private void UpdateSync(ProductAssemblyRecord row) =>
        _recordService.UpdateAsync(row).GetAwaiter().GetResult();

    private void PersistFireForget()
    {
        long? id;
        List<ScrewShotData> copyLeft, copyRight, copyOp2;
        lock (_gate)
        {
            id = _activeRecordId;
            copyLeft = [.._op1Left];
            copyRight = [.._op1Right];
            copyOp2 = [.._op2];
        }

        if (id is null)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var rec = await _recordService.GetByIdAsync(id.Value).ConfigureAwait(false);
                if (rec is null)
                {
                    return;
                }

                rec.Op1LeftScrewsJson = JsonSerializer.Serialize(copyLeft);
                rec.Op1RightScrewsJson = JsonSerializer.Serialize(copyRight);
                rec.Op2ScrewsJson = JsonSerializer.Serialize(copyOp2);
                await _recordService.UpdateAsync(rec).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"[追溯] 异步持久化失败 Id={id}");
            }
        });
    }
}

public sealed record ScrewRowSnapshot(int Index, string Torque, string Angle);

public sealed class ProductionUiSnapshot
{
    public string PartNumber { get; init; } = "";
    public string AppearanceBarcode { get; init; } = "";
    public IReadOnlyList<ScrewRowSnapshot> Op1Left { get; init; } = Array.Empty<ScrewRowSnapshot>();
    public IReadOnlyList<ScrewRowSnapshot> Op1Right { get; init; } = Array.Empty<ScrewRowSnapshot>();
    public IReadOnlyList<ScrewRowSnapshot> Op2 { get; init; } = Array.Empty<ScrewRowSnapshot>();
    public float? Op3InitialPull { get; init; }
    public float? Op3FinalPull { get; init; }
    public string AssemblyBarcode { get; init; } = "";
    public bool Op1StationCompleted { get; init; }
    public bool Op2StationCompleted { get; init; }
    public bool Op3StationCompleted { get; init; }

    /// <summary>null：本工位尚未完成一次扫码流程。</summary>
    public bool? Op1LastBarcodeOk { get; init; }

    public bool? Op2LastBarcodeOk { get; init; }
    public bool? Op3LastBarcodeOk { get; init; }

    /// <summary>OK 时显示的条码内容（无则空字符串）。</summary>
    public string Op1LastBarcodeText { get; init; } = "";

    public string Op2LastBarcodeText { get; init; } = "";
    public string Op3LastBarcodeText { get; init; } = "";
}
