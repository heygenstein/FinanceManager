using FinanceManager.Application.Newspaper;

namespace FinanceManager.Api.Endpoints;

public static class NewspaperEndpoints
{
    public static RouteGroupBuilder MapNewspaperEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/newspaper");

        // Günün 8 sayfalık gazetesi: manşet, teknoloji, ekonomi, spor, fırsatlar.
        group.MapGet("/", (INewspaperBuilder builder, CancellationToken ct) => builder.BuildAsync(ct));

        // Haberin tamamı, gazeteden çıkmadan okumak için. Yalnızca haber akışlarından gelmiş adresler.
        group.MapGet("/article", async (string url, ArticleReader reader, CancellationToken ct) =>
            await reader.ReadAsync(url, ct) is { } article ? Results.Ok(article) : Results.NotFound());

        return api;
    }
}
