using FinanceManager.Application.Market;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.Market;

public class YahooMarketDataProvider(
    YahooFinanceClient client,
    IMemoryCache cache,
    ILogger<YahooMarketDataProvider> logger) : IMarketDataProvider
{
    private const string Source = "Yahoo Finance";
    private const decimal GramsPerTroyOunce = 31.1034768m;
    private const int MaxSparklinePoints = 48;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    // Panel sırası. IsDelayed: borsa ve vadeli kontratlar ~15 dk gecikmeli gelir.
    private static readonly (string Symbol, string Name, MarketAssetClass Class, bool IsDelayed)[] Instruments =
    [
        ("XU100.IS", "BIST 100", MarketAssetClass.Index, true),
        ("USDTRY=X", "Dolar", MarketAssetClass.Currency, false),
        ("EURTRY=X", "Euro", MarketAssetClass.Currency, false),
        ("GC=F", "Ons Altın", MarketAssetClass.Commodity, true),
        ("SI=F", "Ons Gümüş", MarketAssetClass.Commodity, true),
        ("BZ=F", "Brent Petrol", MarketAssetClass.Commodity, true),
        ("BTC-USD", "Bitcoin", MarketAssetClass.Crypto, false),
        ("ETH-USD", "Ethereum", MarketAssetClass.Crypto, false),
    ];

    public async Task<IReadOnlyList<MarketQuote>> GetOverviewQuotesAsync(CancellationToken cancellationToken = default)
    {
        // Önbellek: panel her açıldığında Yahoo'ya gitmeyelim; 60 sn içinde aynı sonucu döndür.
        return await cache.GetOrCreateAsync("market:overview", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return await FetchAsync(cancellationToken);
        }) ?? [];
    }

    private async Task<IReadOnlyList<MarketQuote>> FetchAsync(CancellationToken cancellationToken)
    {
        // Tüm sembolleri paralel çek: 8 istek sırayla değil, aynı anda gider.
        var tasks = Instruments.ToDictionary(i => i.Symbol, i => TryGetChartAsync(i.Symbol, cancellationToken));
        await Task.WhenAll(tasks.Values);

        var quotes = new List<MarketQuote>();
        foreach (var (symbol, name, assetClass, isDelayed) in Instruments)
        {
            var chart = tasks[symbol].Result;
            if (chart is null) continue;

            quotes.Add(ToQuote(symbol, name, assetClass, isDelayed, chart));

            // Gram altın Yahoo'da yok: ons altın (USD) × dolar kuru / 31,10 gram ile hesaplanır.
            if (symbol == "EURTRY=X")
            {
                var gramGold = BuildGramGold(tasks["GC=F"].Result, tasks["USDTRY=X"].Result);
                if (gramGold is not null) quotes.Add(gramGold);
            }
        }
        return quotes;
    }

    private async Task<YahooChart?> TryGetChartAsync(string symbol, CancellationToken cancellationToken)
    {
        try
        {
            return await client.GetIntradayChartAsync(symbol, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Bir sembol alınamazsa diğerleri yine gösterilsin; sadece logla.
            logger.LogWarning(ex, "Piyasa verisi alınamadı: {Symbol}", symbol);
            return null;
        }
    }

    private static MarketQuote ToQuote(string symbol, string name, MarketAssetClass assetClass, bool isDelayed, YahooChart chart)
        => new(symbol, name, assetClass, chart.Price, chart.PreviousClose, chart.Currency,
               chart.AsOf, Source, isDelayed, Downsample(chart.Closes));

    private static MarketQuote? BuildGramGold(YahooChart? ounce, YahooChart? usdTry)
    {
        if (ounce is null || usdTry is null) return null;

        decimal ToGram(decimal ouncePrice, decimal rate) => Math.Round(ouncePrice * rate / GramsPerTroyOunce, 2);

        return new MarketQuote(
            Symbol: "GRAM-ALTIN",
            Name: "Gram Altın",
            AssetClass: MarketAssetClass.Commodity,
            Price: ToGram(ounce.Price, usdTry.Price),
            PreviousClose: ToGram(ounce.PreviousClose, usdTry.PreviousClose),
            Currency: "TRY",
            AsOf: ounce.AsOf < usdTry.AsOf ? ounce.AsOf : usdTry.AsOf,
            Source: $"{Source} (ons × USD/TRY ile hesaplanan)",
            IsDelayed: true,
            Sparkline: Downsample(ounce.Closes.Select(c => ToGram(c, usdTry.Price)).ToList()));
    }

    // Mini grafik için çok fazla nokta gereksiz: eşit aralıklarla en fazla N nokta seç.
    private static IReadOnlyList<decimal> Downsample(IReadOnlyList<decimal> raw)
    {
        var points = RemoveSpikes(raw);
        if (points.Count <= MaxSparklinePoints) return points;
        var step = (double)(points.Count - 1) / (MaxSparklinePoints - 1);
        return Enumerable.Range(0, MaxSparklinePoints).Select(i => points[(int)Math.Round(i * step)]).ToList();
    }

    // Hampel filtresi: Yahoo'nun gün içi verisinde ara sıra tek bir hatalı nokta (ani iğne) olur.
    // Her noktayı komşularının ortancasıyla (median) kıyaslar; komşularından aşırı sapan TEK noktayı
    // ortancayla değiştirir. Gerçek ve kalıcı fiyat hareketleri birden çok noktaya yayıldığı için etkilenmez.
    // Yalnızca mini grafiğe uygulanır; gösterilen fiyat ve değişim yüzdesi ham veriden gelir.
    private static List<decimal> RemoveSpikes(IReadOnlyList<decimal> points, int halfWindow = 3, decimal threshold = 4m)
    {
        var result = points.ToList();
        for (var i = 0; i < points.Count; i++)
        {
            var window = points
                .Skip(Math.Max(0, i - halfWindow))
                .Take(Math.Min(points.Count, i + halfWindow + 1) - Math.Max(0, i - halfWindow))
                .ToList();
            if (window.Count < 3) continue;

            var median = Median(window);
            var mad = Median(window.Select(v => Math.Abs(v - median)).ToList());   // ortanca mutlak sapma
            if (mad > 0 && Math.Abs(points[i] - median) > threshold * 1.4826m * mad)
                result[i] = median;
        }
        return result;
    }

    private static decimal Median(List<decimal> values)
    {
        var sorted = values.Order().ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2 : sorted[mid];
    }
}
