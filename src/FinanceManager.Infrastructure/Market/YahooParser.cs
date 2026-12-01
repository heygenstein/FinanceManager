using System.Text.Json;
using System.Text.RegularExpressions;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Market;

namespace FinanceManager.Infrastructure.Market;

// Yahoo JSON yanıtlarının ayrıştırılması. Ağdan bağımsız ve "static": örnek JSON ile test edilir.
public static partial class YahooParser
{
    // chart.result[0].meta (fiyat bilgileri) + indicators.quote[0].close (15 dakikalık kapanışlar)
    public static YahooChart ParseIntraday(JsonElement root)
    {
        var result = Result(root);
        var meta = result.GetProperty("meta");
        var closes = Series(result, "close").Where(c => c is not null).Select(c => c!.Value).ToList();

        return new YahooChart(
            Price: meta.GetProperty("regularMarketPrice").GetDecimal(),
            PreviousClose: meta.TryGetProperty("chartPreviousClose", out var prev) ? prev.GetDecimal() : 0m,
            Currency: String(meta, "currency"),
            AsOf: DateTimeOffset.FromUnixTimeSeconds(meta.GetProperty("regularMarketTime").GetInt64()),
            Closes: closes);
    }

    public static DailyHistory ParseDaily(JsonElement root)
    {
        var result = Result(root);
        var meta = result.GetProperty("meta");

        // Zaman damgaları UTC saniye; günü, borsanın kendi saat dilimine göre belirle (gmtoffset saniye).
        var offset = meta.TryGetProperty("gmtoffset", out var g) ? g.GetInt64() : 0;
        var timestamps = result.TryGetProperty("timestamp", out var ts) ? ts.EnumerateArray().Select(t => t.GetInt64()).ToList() : [];

        var opens = Series(result, "open");
        var highs = Series(result, "high");
        var lows = Series(result, "low");
        var closes = Series(result, "close");
        var volumes = result.GetProperty("indicators").GetProperty("quote")[0].TryGetProperty("volume", out var v)
            ? v.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt64() : (long?)null).ToList()
            : [];

        var bars = new Dictionary<DateOnly, DailyBar>();
        for (var i = 0; i < timestamps.Count && i < closes.Count; i++)
        {
            if (closes[i] is not { } close) continue;   // işlem olmayan günler null gelir
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(timestamps[i] + offset).UtcDateTime);
            // Aynı güne iki çubuk gelirse (gün içi canlı çubuk) sonuncusu kazanır.
            bars[date] = new DailyBar(date,
                opens.ElementAtOrDefault(i) ?? close,
                highs.ElementAtOrDefault(i) ?? close,
                lows.ElementAtOrDefault(i) ?? close,
                close,
                volumes.ElementAtOrDefault(i));
        }

        var info = new InstrumentInfo(
            Symbol: String(meta, "symbol"),
            Name: CleanName(String(meta, "longName") is { Length: > 0 } longName ? longName : String(meta, "shortName")),
            AssetClass: MapAssetClass(String(meta, "instrumentType")),
            Currency: String(meta, "currency"),
            Exchange: String(meta, "fullExchangeName"));

        return new DailyHistory(info, bars.Values.OrderBy(b => b.Date).ToList());
    }

    public static IReadOnlyList<InstrumentInfo> ParseSearch(JsonElement root)
    {
        if (!root.TryGetProperty("quotes", out var quotes)) return [];

        return quotes.EnumerateArray()
            .Where(q => q.TryGetProperty("symbol", out _) && SupportedTypes.Contains(String(q, "quoteType")))
            .Select(q => new InstrumentInfo(
                Symbol: String(q, "symbol"),
                Name: CleanName(String(q, "longname") is { Length: > 0 } l ? l : String(q, "shortname")),
                AssetClass: MapAssetClass(String(q, "quoteType")),
                Currency: "",
                Exchange: String(q, "exchDisp")))
            .Where(i => i.Name.Length > 0)
            // Borsa İstanbul sonuçları önce gelsin.
            .OrderByDescending(i => i.Symbol.EndsWith(".IS", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public static MarketAssetClass MapAssetClass(string yahooType) => yahooType.ToUpperInvariant() switch
    {
        "INDEX" => MarketAssetClass.Index,
        "CURRENCY" => MarketAssetClass.Currency,
        "FUTURE" => MarketAssetClass.Commodity,
        "CRYPTOCURRENCY" => MarketAssetClass.Crypto,
        "ETF" or "MUTUALFUND" => MarketAssetClass.Fund,
        _ => MarketAssetClass.Equity
    };

    // "Türk Hava Yollari Anonim Ortakligi" -> "Türk Hava Yollari"
    public static string CleanName(string name)
    {
        var cleaned = LegalSuffix().Replace(name.Trim(), "").Trim().TrimEnd(',', '.').Trim();
        return cleaned.Length > 0 ? cleaned : name.Trim();
    }

    [GeneratedRegex(@"(\s+(ve\s+Ticaret|Sanayi\s+ve\s+Ticaret))?\s+(Anonim\s+(Sirketi|Şirketi|Ortakligi|Ortaklığı)|A\.?\s?[SŞ]\.?)$", RegexOptions.IgnoreCase)]
    private static partial Regex LegalSuffix();

    // Aramada gösterilen türler (opsiyon, vadeli opsiyon vb. hariç).
    private static readonly HashSet<string> SupportedTypes =
        ["EQUITY", "INDEX", "CURRENCY", "FUTURE", "CRYPTOCURRENCY", "ETF", "MUTUALFUND"];

    private static JsonElement Result(JsonElement root) => root.GetProperty("chart").GetProperty("result")[0];

    private static List<decimal?> Series(JsonElement result, string name)
    {
        var quote = result.GetProperty("indicators").GetProperty("quote")[0];
        if (!quote.TryGetProperty(name, out var array)) return [];
        return array.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : (decimal?)null).ToList();
    }

    private static string String(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
}
