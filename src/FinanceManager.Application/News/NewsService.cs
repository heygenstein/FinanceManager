using FinanceManager.Domain.News;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.News;

public class NewsService(
    INewsFeedSource source, INewsRepository repository, ITranslator translator, IArticleFetcher pages, TimeProvider time, ILogger<NewsService> logger)
{
    // Ücretsiz, herkese açık RSS akışları. Aynı haberi kaç kaynağın verdiği, haberin önemini belirler (bkz. StoryClusterer).
    public static readonly IReadOnlyList<NewsFeed> Feeds =
    [
        // Türkiye ekonomisi: KAP ve Haberler sayfasındaki haber bandı (gazetede değil).
        new("AA", "https://www.aa.com.tr/tr/rss/default?cat=ekonomi", NewsSection.Economy),
        new("Bloomberg HT", "https://www.bloomberght.com/rss/tum-haberler.xml", NewsSection.Economy),
        new("TRT Haber", "https://www.trthaber.com/ekonomi_articles.rss", NewsSection.Economy),
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/ekonomi", NewsSection.Economy),
        // Dünya'nın tek akışında gündem ve spor da var; sadece ekonomi bölümleri.
        new("Dünya", "https://www.dunya.com/rss?dunya", NewsSection.Economy, ["/ekonomi/", "/finans/", "/sirketler/", "/sektorler/"]),

        // Dünyadan teknoloji (İngilizce, Türkçeye çevrilir)
        new("The Verge", "https://www.theverge.com/rss/index.xml", NewsSection.Technology, Language: "en"),
        new("Ars Technica", "https://feeds.arstechnica.com/arstechnica/index", NewsSection.Technology, Language: "en"),
        new("TechCrunch", "https://techcrunch.com/feed/", NewsSection.Technology, Language: "en"),
        new("Wired", "https://www.wired.com/feed/rss", NewsSection.Technology, Language: "en"),
        new("MIT Technology Review", "https://www.technologyreview.com/feed/", NewsSection.Technology, Language: "en"),
        new("BBC", "https://feeds.bbci.co.uk/news/technology/rss.xml", NewsSection.Technology, Language: "en"),
        new("Engadget", "https://www.engadget.com/rss.xml", NewsSection.Technology, Language: "en"),
        new("Hacker News", "https://news.ycombinator.com/rss", NewsSection.Technology, Language: "en"),

        // Dünya ekonomisi (İngilizce, Türkçeye çevrilir)
        new("BBC", "https://feeds.bbci.co.uk/news/business/rss.xml", NewsSection.WorldEconomy, Language: "en"),
        new("CNBC", "https://www.cnbc.com/id/10000664/device/rss/rss.html", NewsSection.WorldEconomy, Language: "en"),
        new("CNBC", "https://www.cnbc.com/id/20910258/device/rss/rss.html", NewsSection.WorldEconomy, Language: "en"),
        // FT'nin haber sayfaları abonelere açık (metin ve fotoğraf alınamaz); yalnızca piyasa başlıkları,
        // başka kaynaklarla birleşen haberlerin önemini belirlemek için.
        new("Financial Times", "https://www.ft.com/markets?format=rss", NewsSection.WorldEconomy, Language: "en"),

        // Spor (Türkiye)
        new("AA", "https://www.aa.com.tr/tr/rss/default?cat=spor", NewsSection.Sports),
        new("TRT Haber", "https://www.trthaber.com/spor_articles.rss", NewsSection.Sports),
        new("Hürriyet", "https://www.hurriyet.com.tr/rss/spor", NewsSection.Sports),
        new("Habertürk", "https://www.haberturk.com/rss/kategori/spor.xml", NewsSection.Sports),
        new("Sabah", "https://www.sabah.com.tr/rss/spor.xml", NewsSection.Sports),
        new("CNN Türk", "https://www.cnnturk.com/feed/rss/spor/news", NewsSection.Sports),

        // Fırsatlar: indirim topluluğundan teknolojik ürünler + teknoloji sitelerinin indirim haberleri (TL fiyatlar).
        new("Teknoblog", "https://www.teknoblog.com/firsatlar/feed/", NewsSection.Deals),   // yalnızca teknoloji fırsatları
        new("Sıcak Fırsatlar", "https://sicakfirsatlar.com/feed.xml", NewsSection.Deals, Filter: FeedFilter.TechProducts),
        new("Webtekno", "https://www.webtekno.com/rss.xml", NewsSection.Deals, Filter: FeedFilter.DealHeadlines),
        new("ShiftDelete", "https://shiftdelete.net/feed", NewsSection.Deals, Filter: FeedFilter.DealHeadlines),
        new("DonanımHaber", "https://www.donanimhaber.com/rss/tum/", NewsSection.Deals, Filter: FeedFilter.DealHeadlines),
    ];

    public const int RetentionDays = 14;
    public const int TranslationBatch = 120;
    public const int MaxImageLookupsPerFeed = 20;

    public async Task<int> SyncAsync(CancellationToken cancellationToken = default)
    {
        var added = 0;
        var failures = 0;
        foreach (var feed in Feeds)
        {
            try
            {
                var fetched = await source.GetAsync(feed, cancellationToken);
                var articles = Prepare(feed, fetched);
                await AddMissingImagesAsync(articles, cancellationToken);
                if (feed.Filter != FeedFilter.None)
                    logger.LogInformation("{Source} süzgeci: {Kept}/{Total} haber alındı", feed.Source, articles.Count, fetched.Count);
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

        await TranslatePendingAsync(cancellationToken);
        await repository.DeleteOlderThanAsync(time.GetUtcNow().AddDays(-RetentionDays), cancellationToken);
        return added;
    }

    // Akıştan gelenleri süz, bölümünü ve dilini işaretle. "static": doğrudan test edilir.
    public static IReadOnlyList<NewsArticle> Prepare(NewsFeed feed, IReadOnlyList<NewsArticle> articles)
        => articles
            .Where(a => feed.Accepts(a.Url) && !HeadlineQuality.IsJunk(a.Title))
            .Where(a => feed.Filter switch
            {
                FeedFilter.TechProducts => TechDeals.IsTechProduct($"{a.Title} {a.Summary}"),
                FeedFilter.DealHeadlines => TechDeals.IsDealHeadline(a.Title) && TechDeals.IsTechProduct($"{a.Title} {a.Summary}"),
                _ => true,
            })
            .Select(a =>
            {
                a.Title = HeadlineQuality.Clean(a.Title);
                a.ImageUrl = ImageQuality.Upgrade(a.ImageUrl);
                a.Section = feed.Section;
                a.Language = feed.Language;
                a.NeedsTranslation = feed.Language != "tr";
                return a;
            })
            .ToList();

    // Kapak fotoğrafı aranmış haberler (uygulama açık kaldıkça). Her haber bir kez denenir; bulunan fotoğraf
    // AddNewAsync ile kayda işlenir. Uygulama yeniden başlarsa fotoğrafı hâlâ olmayanlar bir kez daha denenir.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> ImageLookups = new();

    // Akışı fotoğraf vermeyen haberler (Hacker News, Teknoblog, CNBC, FT) için sayfanın kapak fotoğrafı (og:image).
    // Spor akışlarının hepsi fotoğraflı.
    private async Task AddMissingImagesAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken)
    {
        var fresh = articles
            .Where(a => a.ImageUrl is null && a.Section != NewsSection.Sports && ImageLookups.TryAdd(a.Url, 0))
            .Take(MaxImageLookupsPerFeed)
            .ToList();
        if (fresh.Count == 0) return;
        await Parallel.ForEachAsync(fresh, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
            async (article, ct) => article.ImageUrl = ImageQuality.Upgrade(await pages.FetchImageAsync(article.Url, ct)));
    }

    // Çeviri bekleyen haberleri yerel çeviri sunucusuna gönderir. Sunucu kapalıysa haberler İngilizce görünür
    // ve bir sonraki senkronda (15 dk) yeniden denenir.
    public async Task<int> TranslatePendingAsync(CancellationToken cancellationToken = default)
    {
        var pending = await repository.GetPendingTranslationAsync(TranslationBatch, cancellationToken);
        if (pending.Count == 0) return 0;

        // Başlık ve özet aynı istekte: sunucu özetlerden hangi kelimelerin özel ad olduğunu öğrenir.
        var texts = pending.SelectMany(a => a.Summary is null ? new[] { a.Title } : [a.Title, a.Summary]).ToList();
        var translated = await translator.TranslateAsync(texts, cancellationToken);
        if (translated is null || translated.Count != texts.Count)
        {
            logger.LogInformation("Çeviri sunucusuna ulaşılamadı; {Count} haber çeviri bekliyor", pending.Count);
            return 0;
        }

        var i = 0;
        foreach (var article in pending)
        {
            article.OriginalTitle = article.Title;
            article.Title = Truncate(translated[i++], 400);
            if (article.Summary is not null) article.Summary = Truncate(translated[i++], 400);
            article.NeedsTranslation = false;
        }
        await repository.SaveTranslationsAsync(pending, cancellationToken);
        return pending.Count;
    }

    // Türkiye ekonomisi haber bandı (KAP ve Haberler sayfası, finans paneli).
    public async Task<IReadOnlyList<NewsView>> GetLatestAsync(int limit, CancellationToken cancellationToken = default)
        => (await repository.GetLatestAsync(Math.Clamp(limit, 1, 200), NewsSection.Economy, cancellationToken))
            .Select(a => new NewsView(a.Id, a.Source, a.Title, a.Url, a.PublishedAt))
            .ToList();

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
}
