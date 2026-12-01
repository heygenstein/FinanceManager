using System.Text.RegularExpressions;
using FinanceManager.Application.Common;

namespace FinanceManager.Application.Market;

public partial class WatchlistService(
    IInstrumentRepository instruments,
    IPriceHistoryRepository prices,
    IMarketDataProvider provider,
    PriceHistoryService history,
    TimeProvider time)
{
    public const int MaxItems = 40;

    // Yahoo sembolleri: harf, rakam ve . - = ^ karakterleri (THYAO.IS, BTC-USD, USDTRY=X, ^GSPC).
    [GeneratedRegex(@"^[A-Z0-9.\-=^]{1,20}$")]
    private static partial Regex SymbolPattern();

    public static string NormalizeSymbol(string symbol) => symbol.Trim().ToUpperInvariant();

    public async Task<IReadOnlyList<WatchlistEntry>> GetAsync(CancellationToken cancellationToken = default)
    {
        var items = await instruments.GetWatchlistAsync(cancellationToken);
        var yearAgo = DateOnly.FromDateTime(time.GetLocalNow().DateTime).AddYears(-1);

        // Canlı fiyatlar paralel çekilir (her biri ayrıca 60 sn önbellekli).
        var quoteTasks = items
            .Select(i => provider.GetQuoteAsync(i.Instrument!.Symbol, i.Instrument.Name, i.Instrument.AssetClass, cancellationToken))
            .ToList();
        var quotes = await Task.WhenAll(quoteTasks);

        var entries = new List<WatchlistEntry>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var instrument = items[i].Instrument!;
            var (high, low) = await prices.GetRangeAsync(instrument.Id, yearAgo, cancellationToken);
            var lastDate = await prices.GetLastDateAsync(instrument.Id, cancellationToken);
            entries.Add(new WatchlistEntry(
                instrument.Id, instrument.Symbol, instrument.Name, instrument.AssetClass, instrument.Currency,
                quotes[i], high, low, lastDate));
        }
        return entries;
    }

    public async Task<int> AddAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeSymbol(symbol);
        if (!SymbolPattern().IsMatch(normalized))
            throw new BusinessRuleException("Geçersiz sembol. Örnek: THYAO.IS, BTC-USD, USDTRY=X");

        if (await instruments.CountWatchlistAsync(cancellationToken) >= MaxItems)
            throw new BusinessRuleException($"Takip listesine en fazla {MaxItems} araç eklenebilir.");

        var instrument = await instruments.GetBySymbolAsync(normalized, cancellationToken)
                         ?? await history.CreateFromSourceAsync(normalized, cancellationToken)
                         ?? throw new BusinessRuleException($"“{normalized}” sembolü veri kaynağında bulunamadı.");

        if (await instruments.IsInWatchlistAsync(instrument.Id, cancellationToken))
            throw new BusinessRuleException($"{instrument.Name} zaten takip listende.");

        await instruments.AddToWatchlistAsync(instrument.Id, time.GetUtcNow(), cancellationToken);
        return instrument.Id;
    }

    public async Task RemoveAsync(int instrumentId, CancellationToken cancellationToken = default)
    {
        if (!await instruments.RemoveFromWatchlistAsync(instrumentId, cancellationToken))
            throw new BusinessRuleException("Bu araç takip listesinde değil.");
    }
}
