using FinanceManager.Domain.News;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.News;

public class NewsService(INewsFeedSource source, INewsRepository repository, TimeProvider time, ILogger<NewsService> logger)
{
    // Ücretsiz, herkese açık RSS akışları; gazetenin bölümlerine göre. Farklı yayın organları bir arada:
    // aynı haberi kaç kaynağın verdiği, haberin önemini belirlemekte kullanılır (bkz. StoryClusterer).
    public static readonly IReadOnlyList<NewsFeed> Feeds =
    [
        // Ekonomi
        new("AA", "https://www.aa.com.tr/tr/rss/default?cat=ekonomi", NewsSection.Economy),
        new("Bloomberg HT", "https://www.bloomberght.com/rss/tum-haberler.xml", NewsSection.Economy),
        new("TRT Haber", "https://www.trthaber.com/ekonomi_articles.rss", NewsSection.Economy),
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/ekonomi", NewsSection.Economy),
        // Dünya'nın tek akışında gündem ve spor da var; sadece ekonomi bölümleri.
        new("Dünya", "https://www.dunya.com/rss?dunya", NewsSection.Economy, ["/ekonomi/", "/finans/", "/sirketler/", "/sektorler/"]),

        // Gündem
        new("AA", "https://www.aa.com.tr/tr/rss/default?cat=guncel", NewsSection.Agenda),
        new("TRT Haber", "https://www.trthaber.com/gundem_articles.rss", NewsSection.Agenda),
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/gundem", NewsSection.Agenda),
        new("Habertürk", "https://www.haberturk.com/rss/kategori/gundem.xml", NewsSection.Agenda),
        new("Sabah", "https://www.sabah.com.tr/rss/gundem.xml", NewsSection.Agenda),
        new("CNN Türk", "https://www.cnnturk.com/feed/rss/turkiye/news", NewsSection.Agenda),

        // Spor
        new("AA", "https://www.aa.com.tr/tr/rss/default?cat=spor", NewsSection.Sports),
        new("TRT Haber", "https://www.trthaber.com/spor_articles.rss", NewsSection.Sports),
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/spor", NewsSection.Sports),
        new("Habertürk", "https://www.haberturk.com/rss/kategori/spor.xml", NewsSection.Sports),
        new("Sabah", "https://www.sabah.com.tr/rss/spor.xml", NewsSection.Sports),
        new("CNN Türk", "https://www.cnnturk.com/feed/rss/spor/news", NewsSection.Sports),

        // Magazin
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/magazin", NewsSection.Magazine),
        new("Habertürk", "https://www.haberturk.com/rss/kategori/magazin.xml", NewsSection.Magazine),
        new("Milliyet", "https://www.milliyet.com.tr/rss/rssnew/magazinrss.xml", NewsSection.Magazine),
        new("CNN Türk", "https://www.cnnturk.com/feed/rss/magazin/news", NewsSection.Magazine),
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
                var articles = (await source.GetAsync(feed, cancellationToken))
                    .Where(a => feed.Accepts(a.Url) && !HeadlineQuality.IsJunk(a.Title))
                    .Select(a => { a.Title = HeadlineQuality.Clean(a.Title); a.Section = feed.Section; return a; })
                    .ToList();
                added += await repository.AddNewAsync(articles, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bir akış bozuksa diğerleri yine okunur.
                failures++;
                logger.LogWarning(ex, "Haber akışı okunamadı: {Source} ({Section})", feed.Source, feed.Section);
            }
        }
        if (failures == Feeds.Count)
            throw new InvalidOperationException("Hiçbir haber akışı okunamadı.");

        await repository.DeleteOlderThanAsync(time.GetUtcNow().AddDays(-RetentionDays), cancellationToken);
        return added;
    }

    // Ekonomi haber bandı (KAP ve Haberler sayfası, finans paneli).
    public async Task<IReadOnlyList<NewsView>> GetLatestAsync(int limit, CancellationToken cancellationToken = default)
        => (await repository.GetLatestAsync(Math.Clamp(limit, 1, 200), NewsSection.Economy, cancellationToken))
            .Select(a => new NewsView(a.Id, a.Source, a.Title, a.Url, a.PublishedAt))
            .ToList();
}
