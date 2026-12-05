using SabahBulteni.Application.Newspaper;

namespace SabahBulteni.Api.Endpoints;

public static class NewspaperEndpoints
{
    public static RouteGroupBuilder MapNewspaperEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/newspaper");

        // Günün 8 sayfalık gazetesi: manşet, teknoloji, ekonomi, spor, fırsatlar.
        group.MapGet("/", (INewspaperBuilder builder, CancellationToken ct) => builder.BuildAsync(ct));

        // Haberin tamamı, gazeteden çıkmadan okumak için. Yalnızca haber akışlarından gelmiş adresler.
        // Aynı haberin birden çok kaynağı varsa hepsi gönderilir (?url=a&url=b); metni alınabilen ilk kaynak okunur.
        group.MapGet("/article", async (string[] url, ArticleReader reader, CancellationToken ct) =>
            await reader.ReadStoryAsync(url, ct) is { } article ? Results.Ok(article) : Results.NotFound());

        return api;
    }
}
