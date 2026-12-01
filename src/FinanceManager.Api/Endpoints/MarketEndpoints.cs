using FinanceManager.Api.Jobs;
using FinanceManager.Application.Market;
using Hangfire;

namespace FinanceManager.Api.Endpoints;

public static class MarketEndpoints
{
    public static RouteGroupBuilder MapMarketEndpoints(this RouteGroupBuilder api)
    {
        var market = api.MapGroup("/market");

        market.MapGet("/overview", (IMarketDataProvider provider, CancellationToken ct) =>
            provider.GetOverviewQuotesAsync(ct));

        market.MapGet("/search", async (string? q, IMarketDataProvider provider, CancellationToken ct) =>
            string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2
                ? []
                : await provider.SearchAsync(q.Trim(), ct));

        // Sembolde "=" ve "^" olabildiği için yol yerine sorgu parametresi: /api/market/history?symbol=USDTRY=X&range=1Y
        market.MapGet("/history", async (string symbol, string? range, PriceHistoryService history, CancellationToken ct) =>
        {
            var view = await history.GetViewAsync(WatchlistService.NormalizeSymbol(symbol), ParseRange(range), ct);
            return view is null ? Results.NotFound() : Results.Ok(view);
        });

        market.MapGet("/tcmb", async (TcmbRatesService tcmb, CancellationToken ct) =>
            await tcmb.GetLatestAsync(ct) is { } view ? Results.Ok(view) : Results.NoContent());

        var watchlist = api.MapGroup("/watchlist");

        watchlist.MapGet("/", (WatchlistService service, CancellationToken ct) => service.GetAsync(ct));

        watchlist.MapPost("/", async (AddWatchlistRequest request, WatchlistService service, CancellationToken ct) =>
        {
            var id = await service.AddAsync(request.Symbol ?? "", ct);
            return TypedResults.Created($"/api/watchlist/{id}", new { InstrumentId = id });
        });

        watchlist.MapDelete("/{instrumentId:int}", async (int instrumentId, WatchlistService service, CancellationToken ct) =>
        {
            await service.RemoveAsync(instrumentId, ct);
            return TypedResults.NoContent();
        });

        var system = api.MapGroup("/system");

        system.MapGet("/data-sources", (DataSourceMonitor monitor, CancellationToken ct) => monitor.GetStatusesAsync(ct));

        // "Şimdi güncelle": işi Hangfire kuyruğuna koyar, hemen 202 döner; iş arka planda çalışır.
        system.MapPost("/data-sources/{source}/refresh", (string source, IBackgroundJobClient background) =>
            JobSchedule.Enqueue(background, source) ? Results.Accepted() : Results.NotFound());

        return api;
    }

    private static ChartRange ParseRange(string? range) => range?.ToUpperInvariant() switch
    {
        "1M" => ChartRange.OneMonth,
        "3M" => ChartRange.ThreeMonths,
        "6M" => ChartRange.SixMonths,
        "5Y" => ChartRange.FiveYears,
        _ => ChartRange.OneYear
    };
}

public record AddWatchlistRequest(string? Symbol);
