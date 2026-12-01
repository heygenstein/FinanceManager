using FinanceManager.Domain.Market;

namespace FinanceManager.Application.Market;

// Veri kaynağından gelen bir günlük fiyat çubuğu.
public record DailyBar(DateOnly Date, decimal Open, decimal High, decimal Low, decimal Close, long? Volume);

// Aramada ya da doğrulamada dönen araç bilgisi.
public record InstrumentInfo(string Symbol, string Name, MarketAssetClass AssetClass, string Currency, string Exchange);

// Kaynaktan çekilen geçmiş: aracın bilgisi + günlük çubuklar.
public record DailyHistory(InstrumentInfo Instrument, IReadOnlyList<DailyBar> Bars);

// Kaynaktan çekme aralığı. Ne kadar eski veri eksikse o kadar geniş aralık istenir.
public enum HistoryRange
{
    FiveDays,
    OneMonth,
    ThreeMonths,
    OneYear,
    FiveYears
}

// Ekranda gösterilecek grafik aralığı (1A, 3A, 6A, 1Y, 5Y).
public enum ChartRange
{
    OneMonth,
    ThreeMonths,
    SixMonths,
    OneYear,
    FiveYears
}

public record PricePoint(DateOnly Date, decimal Close);

public record PriceHistoryView(
    string Symbol,
    string Name,
    string Currency,
    MarketAssetClass AssetClass,
    IReadOnlyList<PricePoint> Points,
    decimal? High,
    decimal? Low,
    decimal? ChangePercent);   // aralığın başından sonuna değişim

// Takip listesindeki bir satır: kayıtlı araç + canlı fiyat (alınabildiyse) + 52 haftalık aralık.
public record WatchlistEntry(
    int InstrumentId,
    string Symbol,
    string Name,
    MarketAssetClass AssetClass,
    string Currency,
    MarketQuote? Quote,
    decimal? Week52High,
    decimal? Week52Low,
    DateOnly? LastHistoryDate);

public record TcmbBulletin(DateOnly Date, string BulletinNo, IReadOnlyList<TcmbRate> Rates);

public record DataSourceStatus(
    string Source,
    string Title,
    string Description,
    DateTimeOffset? LastSuccessAt,
    DateTimeOffset? LastRunAt,
    bool LastRunSucceeded,
    string? LastError,
    int LastItemCount,
    bool IsStale);
