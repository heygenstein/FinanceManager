using FinanceManager.Application.News;

namespace FinanceManager.Api.Endpoints;

public static class NewsEndpoints
{
    public static RouteGroupBuilder MapNewsEndpoints(this RouteGroupBuilder api)
    {
        // /api/disclosures?scope=watchlist|important|all&days=3
        api.MapGet("/disclosures", (string? scope, int? days, DisclosureService service, CancellationToken ct) =>
            service.GetAsync(ParseScope(scope), days ?? 3, ct));

        api.MapGet("/news", (int? limit, NewsService service, CancellationToken ct) =>
            service.GetLatestAsync(limit ?? 60, ct));

        return api;
    }

    private static DisclosureScope ParseScope(string? scope) => scope?.ToLowerInvariant() switch
    {
        "watchlist" => DisclosureScope.Watchlist,
        "all" => DisclosureScope.All,
        _ => DisclosureScope.Important
    };
}
