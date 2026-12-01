using FinanceManager.Application.Market;

namespace FinanceManager.Api.Endpoints;

public static class MarketEndpoints
{
    public static RouteGroupBuilder MapMarketEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/market/overview", (IMarketDataProvider provider, CancellationToken ct) =>
            provider.GetOverviewQuotesAsync(ct));

        return api;
    }
}
