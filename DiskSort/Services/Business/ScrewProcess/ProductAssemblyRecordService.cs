using DiskSortMachine.APP.Models;
using INET.Tools;
using SqlSugar;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.ScrewProcess;

/// <summary>总成追溯记录数据库访问</summary>
public class ProductAssemblyRecordService
{
    private readonly ISqlSugarClient _db;
    private readonly AppLogger _logger;

    public ProductAssemblyRecordService(
        ISqlSugarClient db,
        [Inject(Name = nameof(ProductAssemblyRecordService))] AppLogger logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<long> InsertDraftAsync(ProductAssemblyRecord record, CancellationToken ct = default)
    {
        record.CreatedAtUtc = DateTime.UtcNow;
        record.UpdatedAtUtc = record.CreatedAtUtc;
        return await _db.Insertable(record).ExecuteReturnBigIdentityAsync(ct);
    }

    public async Task UpdateAsync(ProductAssemblyRecord record, CancellationToken ct = default)
    {
        record.UpdatedAtUtc = DateTime.UtcNow;
        await _db.Updateable(record).ExecuteCommandAsync(ct);
    }

    public async Task<ProductAssemblyRecord?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var list = await _db.Queryable<ProductAssemblyRecord>()
            .Where(r => r.Id == id)
            .Take(1)
            .ToListAsync(ct);
        return list.Count > 0 ? list[0] : null;
    }

    /// <summary>按外观码查找「进行中」记录（未完成总成），用于各工位先查后更</summary>
    public async Task<ProductAssemblyRecord?> GetIncompleteByAppearanceBarcodeAsync(
        string appearanceBarcode,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(appearanceBarcode))
        {
            return null;
        }

        var key = appearanceBarcode.Trim();
        var list = await _db.Queryable<ProductAssemblyRecord>()
            .Where(r => r.AppearanceBarcode == key && r.CompletedAtUtc == null)
            .OrderBy(r => r.Id, OrderByType.Desc)
            .Take(1)
            .ToListAsync(ct);
        return list.Count > 0 ? list[0] : null;
    }

    /// <summary>按外观码取最新一条（任意状态），用于判断是否已有完成记录</summary>
    public async Task<ProductAssemblyRecord?> GetLatestByAppearanceBarcodeAsync(
        string appearanceBarcode,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(appearanceBarcode))
        {
            return null;
        }

        var key = appearanceBarcode.Trim();
        var list = await _db.Queryable<ProductAssemblyRecord>()
            .Where(r => r.AppearanceBarcode == key)
            .OrderBy(r => r.Id, OrderByType.Desc)
            .Take(1)
            .ToListAsync(ct);
        return list.Count > 0 ? list[0] : null;
    }

    /// <summary>最近完成的总成记录（总成码非空），用于汇总表</summary>
    public async Task<List<ProductAssemblyRecord>> QueryLatestCompletedAsync(int take, CancellationToken ct = default)
    {
        return await _db.Queryable<ProductAssemblyRecord>()
            .Where(r => r.CompletedAtUtc != null)
            .Where(r => r.AssemblyBarcode != null && r.AssemblyBarcode != "")
            .OrderBy(r => r.CompletedAtUtc, OrderByType.Desc)
            .Take(take)
            .ToListAsync(ct);
    }
}
