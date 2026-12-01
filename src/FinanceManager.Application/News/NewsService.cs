using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.News;

public class NewsService(INewsFeedSource source, INewsRepository repository, TimeProvider time, ILogger<NewsService> logger)
{
    // Ücretsiz, herkese açık RSS akışları. Sadece başlık + bağlantı kullanılır.
    public static readonly IReadOnlyList<NewsFeed> Feeds =
    [
        new("AA", "https://www.aa.com.tr/tr/rss/default?cat=ekonomi"),
        new("Bloomberg HT", "https://www.bloomberght.com/rss/tum-haberler.xml"),
        new("TRT Haber", "https://www.trthaber.com/ekonomi_articles.rss"),
        // Dünya'nın tek akışında gündem ve spor da var; sadece ekonomi bölümleri.
        new("Dünya", "https://www.dunya.com/rss?dunya", ["/ekonomi/", "/finans/", "/sirketler/", "/sektorler/"]),
    ];

    public const int RetentionDays = 14;

    public async Task<int> SyncAsync(CancellationToken cancellationToken = default)
    {
        var added = 0;
        var failures = 0;
        foreach (var feed in Feeds)
        {
            try
            {
                var articles = (await source.GetAsync(feed, cancellationToken)).Where(a => feed.Accepts(a.Url)).ToList();
                added += await repository.AddNewAsync(articles, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bir akış bozuksa diğerleri yine okunur.
                failures++;
                logger.LogWarning(ex, "Haber akışı okunamadı: {Source}", feed.Source);
            }
        }
        if (failures == Feeds.Count)
            throw new InvalidOperationException("Hiçbir haber akışı okunamadı.");

        await repository.DeleteOlderThanAsync(time.GetUtcNow().AddDays(-RetentionDays), cancellationToken);
        return added;
    }

    public async Task<IReadOnlyList<NewsView>> GetLatestAsync(int limit, CancellationToken cancellationToken = default)
        => (await repository.GetLatestAsync(Math.Clamp(limit, 1, 200), cancellationToken))
            .Select(a => new NewsView(a.Id, a.Source, a.Title, a.Url, a.PublishedAt))
            .ToList();
}
