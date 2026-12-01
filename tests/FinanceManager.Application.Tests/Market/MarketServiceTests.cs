using FinanceManager.Application.Common;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Market;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Application.Tests.Market;

public class PriceHistoryRangeTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    [Theory]
    [InlineData(null, HistoryRange.FiveYears)]     // hiç veri yok: 5 yıl
    [InlineData(0, HistoryRange.FiveDays)]         // bugün çekilmiş
    [InlineData(4, HistoryRange.FiveDays)]         // hafta sonu kapalı kaldı
    [InlineData(12, HistoryRange.OneMonth)]        // tatil dönüşü
    [InlineData(60, HistoryRange.ThreeMonths)]
    [InlineData(200, HistoryRange.OneYear)]
    [InlineData(400, HistoryRange.FiveYears)]
    public void ChooseRange_CoversTheGap(int? daysSinceLast, HistoryRange expected)
    {
        DateOnly? last = daysSinceLast is { } d ? Today.AddDays(-d) : null;
        Assert.Equal(expected, PriceHistoryService.ChooseRange(last, Today));
    }
}

public class TcmbDatesTests
{
    [Fact]
    public void DatesToFetch_SkipsWeekendsAndStartsAfterLastStored()
    {
        // Son kayıt Perşembe 26 Kasım; bugün Salı 1 Aralık.
        var dates = TcmbRatesService.DatesToFetch(new DateOnly(2026, 11, 26), new DateOnly(2026, 12, 1));

        Assert.Equal([new(2026, 11, 27), new(2026, 11, 30), new(2026, 12, 1)], dates);
    }

    [Fact]
    public void DatesToFetch_GoesBackAtMostTenDays()
    {
        var dates = TcmbRatesService.DatesToFetch(null, new DateOnly(2026, 12, 1));

        Assert.Equal(new DateOnly(2026, 11, 23), dates[0]);   // 21 Kasım Cumartesi, 22 Pazar atlanır
        Assert.Equal(new DateOnly(2026, 12, 1), dates[^1]);
    }

    [Fact]
    public void DatesToFetch_UpToDate_ReturnsNothing()
    {
        Assert.Empty(TcmbRatesService.DatesToFetch(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1)));
    }
}

public class WatchlistServiceTests
{
    private readonly FakeInstrumentRepository _instruments = new();
    private readonly FakePriceHistoryRepository _prices = new();
    private readonly FakeMarketDataProvider _provider = new();

    private WatchlistService CreateService()
    {
        var time = TestClock.At(2026, 12, 1);
        var history = new PriceHistoryService(_instruments, _prices, _provider, time);
        return new WatchlistService(_instruments, _prices, _provider, history, time);
    }

    [Theory]
    [InlineData("")]
    [InlineData("THY AO")]
    [InlineData("<script>")]
    public async Task AddAsync_InvalidSymbol_Throws(string symbol)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(symbol));
    }

    [Fact]
    public async Task AddAsync_NewSymbol_CreatesInstrumentStoresHistoryAndAddsToWatchlist()
    {
        await CreateService().AddAsync("  thyao.is ");

        var instrument = Assert.Single(_instruments.Instruments);
        Assert.Equal("THYAO.IS", instrument.Symbol);
        Assert.Single(_instruments.Watchlist);
        Assert.Equal(2, _prices.Stored[instrument.Id].Count);
    }

    [Fact]
    public async Task AddAsync_UnknownSymbol_Throws()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync("YOKBOYLE.IS"));
        Assert.Contains("bulunamadı", ex.Message);
    }

    [Fact]
    public async Task AddAsync_Twice_Throws()
    {
        await CreateService().AddAsync("THYAO.IS");
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync("THYAO.IS"));
    }

    [Fact]
    public async Task RemoveAsync_NotInWatchlist_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().RemoveAsync(123));
    }
}

public class DataSourceMonitorTests
{
    private readonly FakeDataSourceRunRepository _runs = new();

    [Fact]
    public async Task RunAsync_Success_RecordsItemCount()
    {
        var monitor = new DataSourceMonitor(_runs, TestClock.At(2026, 12, 1), NullLogger<DataSourceMonitor>.Instance);

        await monitor.RunAsync(DataSources.Tcmb, _ => Task.FromResult(42));

        var run = Assert.Single(_runs.Runs);
        Assert.True(run.Succeeded);
        Assert.Equal(42, run.ItemCount);
    }

    [Fact]
    public async Task RunAsync_Failure_RecordsErrorAndRethrows()
    {
        var monitor = new DataSourceMonitor(_runs, TestClock.At(2026, 12, 1), NullLogger<DataSourceMonitor>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            monitor.RunAsync(DataSources.Tcmb, _ => throw new InvalidOperationException("TCMB yanıt vermedi")));

        var run = Assert.Single(_runs.Runs);
        Assert.False(run.Succeeded);
        Assert.Equal("TCMB yanıt vermedi", run.Error);
    }

    [Fact]
    public async Task GetStatusesAsync_OldSuccess_IsStale()
    {
        var time = TestClock.At(2026, 12, 1);
        var monitor = new DataSourceMonitor(_runs, time, NullLogger<DataSourceMonitor>.Instance);
        await monitor.RunAsync(DataSources.PriceHistory, _ => Task.FromResult(1));

        Assert.False((await monitor.GetStatusesAsync()).Single(s => s.Source == DataSources.PriceHistory).IsStale);

        time.Advance(TimeSpan.FromHours(30));   // eşik 26 saat
        Assert.True((await monitor.GetStatusesAsync()).Single(s => s.Source == DataSources.PriceHistory).IsStale);
    }

    [Fact]
    public async Task GetStatusesAsync_NeverRun_IsStale()
    {
        var monitor = new DataSourceMonitor(_runs, TestClock.At(2026, 12, 1), NullLogger<DataSourceMonitor>.Instance);
        Assert.All(await monitor.GetStatusesAsync(), s => Assert.True(s.IsStale));
    }
}

// --- Sahte piyasa bağımlılıkları ---

internal sealed class FakeMarketDataProvider : IMarketDataProvider
{
    public Task<IReadOnlyList<MarketQuote>> GetOverviewQuotesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MarketQuote>>([]);

    public Task<MarketQuote?> GetQuoteAsync(string symbol, string name, MarketAssetClass assetClass, CancellationToken cancellationToken = default)
        => Task.FromResult<MarketQuote?>(null);

    // Sadece THYAO.IS "var"; diğer her sembol bulunamaz.
    public Task<DailyHistory?> GetDailyHistoryAsync(string symbol, HistoryRange range, CancellationToken cancellationToken = default)
        => Task.FromResult(symbol != "THYAO.IS"
            ? null
            : new DailyHistory(
                new InstrumentInfo("THYAO.IS", "Türk Hava Yollari", MarketAssetClass.Equity, "TRY", "Istanbul"),
                [new DailyBar(new(2026, 11, 30), 315, 316, 314, 315.5m, 100), new DailyBar(new(2026, 12, 1), 316, 320, 315, 319.25m, 200)]));

    public Task<IReadOnlyList<InstrumentInfo>> SearchAsync(string query, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<InstrumentInfo>>([]);
}

internal sealed class FakeInstrumentRepository : IInstrumentRepository
{
    public List<Instrument> Instruments { get; } = [];
    public List<WatchlistItem> Watchlist { get; } = [];

    public Task<Instrument?> GetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
        => Task.FromResult(Instruments.FirstOrDefault(i => i.Symbol == symbol));

    public Task<Instrument> AddAsync(Instrument instrument, CancellationToken cancellationToken = default)
    {
        instrument.Id = Instruments.Count + 1;
        Instruments.Add(instrument);
        return Task.FromResult(instrument);
    }

    public Task<IReadOnlyList<WatchlistItem>> GetWatchlistAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<WatchlistItem>>(Watchlist);

    public Task<bool> IsInWatchlistAsync(int instrumentId, CancellationToken cancellationToken = default)
        => Task.FromResult(Watchlist.Any(w => w.InstrumentId == instrumentId));

    public Task AddToWatchlistAsync(int instrumentId, DateTimeOffset addedAt, CancellationToken cancellationToken = default)
    {
        Watchlist.Add(new WatchlistItem { InstrumentId = instrumentId, AddedAt = addedAt, Instrument = Instruments.First(i => i.Id == instrumentId) });
        return Task.CompletedTask;
    }

    public Task<bool> RemoveFromWatchlistAsync(int instrumentId, CancellationToken cancellationToken = default)
        => Task.FromResult(Watchlist.RemoveAll(w => w.InstrumentId == instrumentId) > 0);

    public Task<int> CountWatchlistAsync(CancellationToken cancellationToken = default) => Task.FromResult(Watchlist.Count);
}

internal sealed class FakePriceHistoryRepository : IPriceHistoryRepository
{
    public Dictionary<int, List<DailyBar>> Stored { get; } = [];

    public Task<DateOnly?> GetLastDateAsync(int instrumentId, CancellationToken cancellationToken = default)
        => Task.FromResult(Stored.TryGetValue(instrumentId, out var bars) && bars.Count > 0 ? bars.Max(b => b.Date) : (DateOnly?)null);

    public Task<int> UpsertAsync(int instrumentId, IReadOnlyList<DailyBar> bars, CancellationToken cancellationToken = default)
    {
        var list = Stored.TryGetValue(instrumentId, out var existing) ? existing : Stored[instrumentId] = [];
        list.RemoveAll(b => bars.Any(n => n.Date == b.Date));
        list.AddRange(bars);
        return Task.FromResult(bars.Count);
    }

    public Task<IReadOnlyList<PricePoint>> GetClosesAsync(int instrumentId, DateOnly from, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PricePoint>>(
            (Stored.GetValueOrDefault(instrumentId) ?? []).Where(b => b.Date >= from).OrderBy(b => b.Date).Select(b => new PricePoint(b.Date, b.Close)).ToList());

    public Task<(decimal? High, decimal? Low)> GetRangeAsync(int instrumentId, DateOnly from, CancellationToken cancellationToken = default)
    {
        var bars = (Stored.GetValueOrDefault(instrumentId) ?? []).Where(b => b.Date >= from).ToList();
        return Task.FromResult<(decimal?, decimal?)>(bars.Count == 0 ? (null, null) : (bars.Max(b => b.High), bars.Min(b => b.Low)));
    }
}

internal sealed class FakeDataSourceRunRepository : IDataSourceRunRepository
{
    public List<DataSourceRun> Runs { get; } = [];

    public Task<long> StartAsync(string source, DateTimeOffset startedAt, CancellationToken cancellationToken = default)
    {
        var run = new DataSourceRun { Id = Runs.Count + 1, Source = source, StartedAt = startedAt };
        Runs.Add(run);
        return Task.FromResult(run.Id);
    }

    public Task FinishAsync(long runId, DateTimeOffset finishedAt, bool succeeded, int itemCount, string? error, CancellationToken cancellationToken = default)
    {
        var run = Runs.Single(r => r.Id == runId);
        run.FinishedAt = finishedAt; run.Succeeded = succeeded; run.ItemCount = itemCount; run.Error = error;
        return Task.CompletedTask;
    }

    public Task<DataSourceRun?> GetLastAsync(string source, CancellationToken cancellationToken = default)
        => Task.FromResult(Runs.Where(r => r.Source == source).OrderByDescending(r => r.StartedAt).FirstOrDefault());

    public Task<DataSourceRun?> GetLastSuccessAsync(string source, CancellationToken cancellationToken = default)
        => Task.FromResult(Runs.Where(r => r.Source == source && r.Succeeded).OrderByDescending(r => r.FinishedAt).FirstOrDefault());
}
