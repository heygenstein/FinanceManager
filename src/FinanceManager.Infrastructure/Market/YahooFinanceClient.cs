using System.Net;
using System.Text.Json;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Market;

namespace FinanceManager.Infrastructure.Market;

// Yahoo Finance'in (resmî olmayan, ücretsiz) uç noktalarının ince bir istemcisi.
// Yalnızca kişisel kullanım içindir; Yahoo bu uç noktaları haber vermeden değiştirebilir.
// "Typed HttpClient": HttpClient'ı DI verir, ömrünü ve bağlantı havuzunu IHttpClientFactory yönetir.
public class YahooFinanceClient(HttpClient http)
{
    public async Task<YahooChart> GetIntradayChartAsync(string symbol, CancellationToken cancellationToken)
    {
        using var json = await GetJsonAsync($"v8/finance/chart/{Uri.EscapeDataString(symbol)}?range=1d&interval=15m", cancellationToken)
            ?? throw new InvalidOperationException($"{symbol} bulunamadı.");
        return YahooParser.ParseIntraday(json.RootElement);
    }

    // Sembol bulunamazsa null.
    public async Task<DailyHistory?> GetDailyHistoryAsync(string symbol, HistoryRange range, CancellationToken cancellationToken)
    {
        var rangeText = range switch
        {
            HistoryRange.FiveDays => "5d",
            HistoryRange.OneMonth => "1mo",
            HistoryRange.ThreeMonths => "3mo",
            HistoryRange.OneYear => "1y",
            _ => "5y"
        };
        using var json = await GetJsonAsync($"v8/finance/chart/{Uri.EscapeDataString(symbol)}?range={rangeText}&interval=1d", cancellationToken);
        return json is null ? null : YahooParser.ParseDaily(json.RootElement);
    }

    public async Task<IReadOnlyList<InstrumentInfo>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        using var json = await GetJsonAsync(
            $"v1/finance/search?q={Uri.EscapeDataString(query)}&quotesCount=10&newsCount=0&listsCount=0", cancellationToken);
        return json is null ? [] : YahooParser.ParseSearch(json.RootElement);
    }

    // 404 -> null (sembol yok). Diğer hatalar istisna olarak yukarı çıkar.
    private async Task<JsonDocument?> GetJsonAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }
}

public record YahooChart(decimal Price, decimal PreviousClose, string Currency, DateTimeOffset AsOf, IReadOnlyList<decimal> Closes);
