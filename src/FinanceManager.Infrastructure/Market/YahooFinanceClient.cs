using System.Text.Json;

namespace FinanceManager.Infrastructure.Market;

// Yahoo Finance'in (resmî olmayan, ücretsiz) chart uç noktasının ince bir istemcisi.
// Yalnızca kişisel kullanım içindir; Yahoo bu uç noktayı haber vermeden değiştirebilir.
// "Typed HttpClient": HttpClient'ı DI verir, ömrünü ve bağlantı havuzunu IHttpClientFactory yönetir.
public class YahooFinanceClient(HttpClient http)
{
    public async Task<YahooChart> GetIntradayChartAsync(string symbol, CancellationToken cancellationToken)
    {
        var url = $"v8/finance/chart/{Uri.EscapeDataString(symbol)}?range=1d&interval=15m";
        await using var stream = await http.GetStreamAsync(url, cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        // Yanıt yapısı: chart.result[0].meta (fiyat bilgileri) ve
        // chart.result[0].indicators.quote[0].close (15 dakikalık kapanışlar).
        var result = json.RootElement.GetProperty("chart").GetProperty("result")[0];
        var meta = result.GetProperty("meta");

        var closes = new List<decimal>();
        if (result.TryGetProperty("indicators", out var indicators)
            && indicators.GetProperty("quote")[0].TryGetProperty("close", out var closeArray))
        {
            foreach (var value in closeArray.EnumerateArray())
                if (value.ValueKind == JsonValueKind.Number)   // veri olmayan aralıklar null gelir
                    closes.Add(value.GetDecimal());
        }

        return new YahooChart(
            Price: meta.GetProperty("regularMarketPrice").GetDecimal(),
            PreviousClose: meta.TryGetProperty("chartPreviousClose", out var prev) ? prev.GetDecimal() : 0m,
            Currency: meta.TryGetProperty("currency", out var currency) ? currency.GetString() ?? "" : "",
            AsOf: DateTimeOffset.FromUnixTimeSeconds(meta.GetProperty("regularMarketTime").GetInt64()),
            Closes: closes);
    }
}

public record YahooChart(decimal Price, decimal PreviousClose, string Currency, DateTimeOffset AsOf, IReadOnlyList<decimal> Closes);
