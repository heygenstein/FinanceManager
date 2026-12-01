using FinanceManager.Domain.Market;

namespace FinanceManager.Application.Market;

// Günlük fiyat geçmişini kaynaktan çekip veritabanında tutar ve grafik için okur.
// Artımlı çalışır: sadece eksik günleri isteyecek kadar geniş bir aralık çeker.
public class PriceHistoryService(
    IInstrumentRepository instruments,
    IPriceHistoryRepository prices,
    IMarketDataProvider provider,
    TimeProvider time)
{
    // Son kayıtlı günden bugüne ne kadar boşluk varsa, onu kapatacak en küçük aralık.
    // Bilgisayar bir hafta kapalı kalsa bile açılışta eksik günler tamamlanır.
    public static HistoryRange ChooseRange(DateOnly? lastDate, DateOnly today)
    {
        if (lastDate is null) return HistoryRange.FiveYears;
        var gap = today.DayNumber - lastDate.Value.DayNumber;
        return gap switch
        {
            <= 4 => HistoryRange.FiveDays,
            <= 25 => HistoryRange.OneMonth,
            <= 85 => HistoryRange.ThreeMonths,
            <= 360 => HistoryRange.OneYear,
            _ => HistoryRange.FiveYears
        };
    }

    public static DateOnly RangeStart(ChartRange range, DateOnly today) => range switch
    {
        ChartRange.OneMonth => today.AddMonths(-1),
        ChartRange.ThreeMonths => today.AddMonths(-3),
        ChartRange.SixMonths => today.AddMonths(-6),
        ChartRange.OneYear => today.AddYears(-1),
        _ => today.AddYears(-5)
    };

    public async Task<int> SyncAsync(Instrument instrument, CancellationToken cancellationToken = default)
    {
        var last = await prices.GetLastDateAsync(instrument.Id, cancellationToken);
        var history = await provider.GetDailyHistoryAsync(instrument.Symbol, ChooseRange(last, Today()), cancellationToken)
            ?? throw new InvalidOperationException($"{instrument.Symbol} için fiyat geçmişi alınamadı.");
        return await prices.UpsertAsync(instrument.Id, history.Bars, cancellationToken);
    }

    // Takip listesindeki tüm araçlar. Biri başarısız olursa diğerleri yine güncellenir;
    // hepsi başarısız olursa hata fırlatılır (kaynak bozuk demektir).
    public async Task<int> SyncWatchlistAsync(CancellationToken cancellationToken = default)
    {
        var watchlist = await instruments.GetWatchlistAsync(cancellationToken);
        var total = 0;
        var failures = new List<string>();

        foreach (var item in watchlist)
        {
            try
            {
                total += await SyncAsync(item.Instrument!, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failures.Add($"{item.Instrument!.Symbol}: {ex.Message}");
            }
        }

        if (watchlist.Count > 0 && failures.Count == watchlist.Count)
            throw new InvalidOperationException("Hiçbir aracın geçmişi alınamadı. " + string.Join(" | ", failures));
        return total;
    }

    // Grafik verisi. Araç henüz kayıtlı değilse (ör. ön sayfadaki BIST 100) kaynaktan çekip kaydeder.
    public async Task<PriceHistoryView?> GetViewAsync(string symbol, ChartRange range, CancellationToken cancellationToken = default)
    {
        var instrument = await instruments.GetBySymbolAsync(symbol, cancellationToken)
                         ?? await CreateFromSourceAsync(symbol, cancellationToken);
        if (instrument is null) return null;

        var from = RangeStart(range, Today());
        var points = await prices.GetClosesAsync(instrument.Id, from, cancellationToken);
        if (points.Count == 0)
        {
            await SyncAsync(instrument, cancellationToken);
            points = await prices.GetClosesAsync(instrument.Id, from, cancellationToken);
        }

        decimal? change = points.Count >= 2 && points[0].Close != 0
            ? Math.Round((points[^1].Close - points[0].Close) / points[0].Close * 100, 2)
            : null;

        return new PriceHistoryView(
            instrument.Symbol, instrument.Name, instrument.Currency, instrument.AssetClass, points,
            points.Count > 0 ? points.Max(p => p.Close) : null,
            points.Count > 0 ? points.Min(p => p.Close) : null,
            change);
    }

    // Kaynakta sembolü doğrular; varsa aracı kaydeder ve 5 yıllık geçmişini yazar.
    public async Task<Instrument?> CreateFromSourceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var history = await provider.GetDailyHistoryAsync(symbol, HistoryRange.FiveYears, cancellationToken);
        if (history is null || history.Bars.Count == 0) return null;

        var info = history.Instrument;
        var instrument = await instruments.AddAsync(new Instrument
        {
            Symbol = info.Symbol,
            Name = info.Name,
            AssetClass = info.AssetClass,
            Currency = info.Currency,
            Exchange = info.Exchange
        }, cancellationToken);

        await prices.UpsertAsync(instrument.Id, history.Bars, cancellationToken);
        return instrument;
    }

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
}
