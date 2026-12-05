using FinanceManager.Domain.News;

namespace FinanceManager.Application.News;

// Kaynaklar (Infrastructure uygular)
public interface IDisclosureSource
{
    // O günün tüm KAP bildirimleri.
    Task<IReadOnlyList<Disclosure>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
}

// Section: akışın gazetedeki bölümü. SectionPaths: akış karışık içerik veriyorsa (gündem, spor...)
// yalnızca bu yollarla başlayan haberler alınır. Language: "en" ise haber Türkçeye çevrilir.
// Filter: akıştan yalnızca teknolojik ürün fırsatlarını ya da indirim haberlerini almak için.
public record NewsFeed(
    string Source,
    string Url,
    NewsSection Section = NewsSection.Economy,
    IReadOnlyList<string>? SectionPaths = null,
    string Language = "tr",
    FeedFilter Filter = FeedFilter.None)
{
    public bool Accepts(string articleUrl)
        => SectionPaths is null
           || (Uri.TryCreate(articleUrl, UriKind.Absolute, out var uri)
               && SectionPaths.Any(p => uri.AbsolutePath.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
}

public interface INewsFeedSource
{
    Task<IReadOnlyList<NewsArticle>> GetAsync(NewsFeed feed, CancellationToken cancellationToken = default);
}

// Depolar (Infrastructure uygular)
public interface IDisclosureRepository
{
    Task<DateTimeOffset?> GetLatestPublishedAtAsync(CancellationToken cancellationToken = default);

    // Yalnızca yeni olanları ekler (Id zaten varsa atlar). Eklenen sayısını döner.
    Task<int> AddNewAsync(IReadOnlyList<Disclosure> disclosures, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Disclosure>> GetSinceAsync(DateTimeOffset since, DisclosureImportance minimum, CancellationToken cancellationToken = default);
}

public interface INewsRepository
{
    Task<int> AddNewAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NewsArticle>> GetLatestAsync(int limit, NewsSection? section = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NewsArticle>> GetSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NewsArticle>> GetPendingTranslationAsync(int limit, CancellationToken cancellationToken = default);
    Task SaveTranslationsAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken = default);
    Task<int> DeleteOlderThanAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default);
    Task<NewsArticle?> GetByUrlAsync(string url, CancellationToken cancellationToken = default);
}

// Arayüze giden şekiller
public enum DisclosureScope
{
    Watchlist,   // sadece takip listemdeki şirketler
    Important,   // önemli olanlar (+ takip listemdekilerin hepsi)
    All          // gürültü dahil her şey
}

public record DisclosureView(
    long Id,
    DateTimeOffset PublishedAt,
    string Company,
    IReadOnlyList<string> StockCodes,
    string Subject,
    string? Summary,
    DisclosureImportance Importance,
    string Url,
    bool IsWatchlisted);

public record NewsView(long Id, string Source, string Title, string Url, DateTimeOffset PublishedAt);

public enum FeedFilter
{
    None,
    TechProducts,    // indirim topluluğu: yalnızca teknolojik ürünler
    DealHeadlines    // teknoloji sitesi: yalnızca "X indirime girdi" haberleri
}

// Yerel çeviri sunucusu. Ulaşılamazsa null döner; haberler çevrilmeyi bekler, sonraki senkronda yeniden denenir.
public interface ITranslator
{
    Task<IReadOnlyList<string>?> TranslateAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}
