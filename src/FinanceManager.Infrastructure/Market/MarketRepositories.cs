using FinanceManager.Application.Market;
using FinanceManager.Domain.Market;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Market;

public class InstrumentRepository(IDbContextFactory<FinanceDbContext> dbFactory) : IInstrumentRepository
{
    public async Task<Instrument?> GetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Instruments.AsNoTracking().FirstOrDefaultAsync(i => i.Symbol == symbol, cancellationToken);
    }

    public async Task<Instrument> AddAsync(Instrument instrument, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Instruments.Add(instrument);
        await db.SaveChangesAsync(cancellationToken);
        return instrument;
    }

    public async Task<IReadOnlyList<WatchlistItem>> GetWatchlistAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.WatchlistItems
            .AsNoTracking()
            .Include(w => w.Instrument)
            .OrderBy(w => w.SortOrder).ThenBy(w => w.AddedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsInWatchlistAsync(int instrumentId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.WatchlistItems.AnyAsync(w => w.InstrumentId == instrumentId, cancellationToken);
    }

    public async Task AddToWatchlistAsync(int instrumentId, DateTimeOffset addedAt, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        // Yeni eklenen listenin sonuna gider.
        var nextOrder = (await db.WatchlistItems.MaxAsync(w => (int?)w.SortOrder, cancellationToken) ?? 0) + 1;
        db.WatchlistItems.Add(new WatchlistItem { InstrumentId = instrumentId, AddedAt = addedAt, SortOrder = nextOrder });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveFromWatchlistAsync(int instrumentId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.WatchlistItems.Where(w => w.InstrumentId == instrumentId).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<int> CountWatchlistAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.WatchlistItems.CountAsync(cancellationToken);
    }
}

public class PriceHistoryRepository(IDbContextFactory<FinanceDbContext> dbFactory) : IPriceHistoryRepository
{
    public async Task<DateOnly?> GetLastDateAsync(int instrumentId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.DailyPrices.Where(p => p.InstrumentId == instrumentId).MaxAsync(p => (DateOnly?)p.Date, cancellationToken);
    }

    public async Task<int> UpsertAsync(int instrumentId, IReadOnlyList<DailyBar> bars, CancellationToken cancellationToken = default)
    {
        if (bars.Count == 0) return 0;
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        // Aralıktaki mevcut kayıtları bir kerede oku: tek tek "var mı?" sorgusu atmayalım.
        var from = bars.Min(b => b.Date);
        var existing = await db.DailyPrices
            .Where(p => p.InstrumentId == instrumentId && p.Date >= from)
            .ToDictionaryAsync(p => p.Date, cancellationToken);

        foreach (var bar in bars)
        {
            if (existing.TryGetValue(bar.Date, out var price))
            {
                // Değişiklik izleme (tracking): sadece değeri değişen alanlar UPDATE'e girer.
                price.Open = bar.Open; price.High = bar.High; price.Low = bar.Low; price.Close = bar.Close; price.Volume = bar.Volume;
            }
            else
            {
                db.DailyPrices.Add(new DailyPrice
                {
                    InstrumentId = instrumentId, Date = bar.Date,
                    Open = bar.Open, High = bar.High, Low = bar.Low, Close = bar.Close, Volume = bar.Volume
                });
            }
        }
        return await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PricePoint>> GetClosesAsync(int instrumentId, DateOnly from, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.DailyPrices
            .Where(p => p.InstrumentId == instrumentId && p.Date >= from)
            .OrderBy(p => p.Date)
            .Select(p => new PricePoint(p.Date, p.Close))
            .ToListAsync(cancellationToken);
    }

    public async Task<(decimal? High, decimal? Low)> GetRangeAsync(int instrumentId, DateOnly from, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var range = await db.DailyPrices
            .Where(p => p.InstrumentId == instrumentId && p.Date >= from)
            .GroupBy(p => p.InstrumentId)
            .Select(g => new { High = g.Max(p => p.High), Low = g.Min(p => p.Low) })
            .FirstOrDefaultAsync(cancellationToken);
        return (range?.High, range?.Low);
    }
}

public class TcmbRateRepository(IDbContextFactory<FinanceDbContext> dbFactory) : ITcmbRateRepository
{
    public async Task<DateOnly?> GetLastDateAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.TcmbRates.MaxAsync(r => (DateOnly?)r.Date, cancellationToken);
    }

    public async Task<int> UpsertAsync(TcmbBulletin bulletin, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        // Aynı günün bülteni yeniden gelirse eskisini tamamen değiştir.
        await db.TcmbRates.Where(r => r.Date == bulletin.Date).ExecuteDeleteAsync(cancellationToken);
        db.TcmbRates.AddRange(bulletin.Rates);
        return await db.SaveChangesAsync(cancellationToken);
    }

    public Task<TcmbBulletin?> GetLatestAsync(CancellationToken cancellationToken = default)
        => GetLatestOnOrBeforeAsync(DateOnly.MaxValue, cancellationToken);

    public Task<TcmbBulletin?> GetLatestBeforeAsync(DateOnly date, CancellationToken cancellationToken = default)
        => GetLatestOnOrBeforeAsync(date.AddDays(-1), cancellationToken);

    private async Task<TcmbBulletin?> GetLatestOnOrBeforeAsync(DateOnly date, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var latestDate = await db.TcmbRates.Where(r => r.Date <= date).MaxAsync(r => (DateOnly?)r.Date, cancellationToken);
        if (latestDate is null) return null;

        var rates = await db.TcmbRates.AsNoTracking().Where(r => r.Date == latestDate).ToListAsync(cancellationToken);
        // TCMB'nin kendi sırası yok; en çok bakılanlar önce, sonra alfabetik.
        string[] first = ["USD", "EUR", "GBP", "CHF", "JPY", "SAR"];
        var ordered = rates
            .OrderBy(r => Array.IndexOf(first, r.CurrencyCode) is var i && i >= 0 ? i : int.MaxValue)
            .ThenBy(r => r.CurrencyCode)
            .ToList();
        return new TcmbBulletin(latestDate.Value, rates.FirstOrDefault()?.BulletinNo ?? "", ordered);
    }
}

public class DataSourceRunRepository(IDbContextFactory<FinanceDbContext> dbFactory) : IDataSourceRunRepository
{
    public async Task<long> StartAsync(string source, DateTimeOffset startedAt, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var run = new DataSourceRun { Source = source, StartedAt = startedAt };
        db.DataSourceRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);
        return run.Id;
    }

    public async Task FinishAsync(long runId, DateTimeOffset finishedAt, bool succeeded, int itemCount, string? error, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        // ExecuteUpdate: okumadan doğrudan UPDATE.
        await db.DataSourceRuns.Where(r => r.Id == runId).ExecuteUpdateAsync(s => s
            .SetProperty(r => r.FinishedAt, finishedAt)
            .SetProperty(r => r.Succeeded, succeeded)
            .SetProperty(r => r.ItemCount, itemCount)
            .SetProperty(r => r.Error, error), cancellationToken);
    }

    public async Task<DataSourceRun?> GetLastAsync(string source, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.DataSourceRuns.AsNoTracking()
            .Where(r => r.Source == source)
            .OrderByDescending(r => r.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DataSourceRun?> GetLastSuccessAsync(string source, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.DataSourceRuns.AsNoTracking()
            .Where(r => r.Source == source && r.Succeeded)
            .OrderByDescending(r => r.FinishedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
