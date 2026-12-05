using FinanceManager.Application.News;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.Newspaper;

// Gazetede tıklanan haberin tamamını getirir ve gerekirse çevirir. Metin veritabanına yazılmaz;
// yalnızca bellekte birkaç saat tutulur. Yalnızca haber akışlarından gelmiş adresler okunur.
public class ArticleReader(INewsRepository news, IArticleFetcher fetcher, ITranslator translator, IMemoryCache cache, ILogger<ArticleReader> logger)
{
    // Bundan kısa metin "tam haber" sayılmaz (abonelik duvarı, video ya da galeri sayfası).
    public const int MinimumTextLength = 600;
    public const int MaxBlocks = 80;

    public async Task<ArticleView?> ReadAsync(string url, CancellationToken cancellationToken = default)
    {
        var article = await news.GetByUrlAsync(url, cancellationToken);
        if (article is null) return null;

        var key = ("article", url);
        if (cache.TryGetValue(key, out ArticleView? cached) && cached is not null) return cached;

        var fetched = await fetcher.FetchAsync(url, cancellationToken);
        IReadOnlyList<ArticleBlock> blocks = fetched?.Blocks.Take(MaxBlocks).ToList() ?? [];
        var complete = blocks.Sum(b => b.Text.Length) >= MinimumTextLength;
        if (!complete) blocks = [];

        var needsTranslation = article.Language != "tr";
        var translated = false;
        if (complete && needsTranslation)
        {
            var texts = blocks.Select(b => b.Text).ToList();
            var result = await translator.TranslateAsync(texts, cancellationToken);
            if (result is not null && result.Count == texts.Count)
            {
                blocks = blocks.Zip(result, (block, text) => block with { Text = text }).ToList();
                translated = true;
            }
            else
            {
                logger.LogInformation("Haber metni çevrilemedi; özgün metin gösteriliyor");
            }
        }

        var view = new ArticleView(
            article.Url, article.Source, article.Title, article.OriginalTitle, article.Summary, article.PublishedAt,
            ImageQuality.Upgrade(article.ImageUrl ?? fetched?.ImageUrl), fetched?.Byline,
            blocks, complete, translated, needsTranslation);

        // Eksik sonuç (okunamadı ya da çevrilemedi) kısa tutulur: çeviri sunucusu açılınca yeniden denenir.
        var good = complete && (translated || !needsTranslation);
        cache.Set(key, view, good ? TimeSpan.FromHours(6) : TimeSpan.FromMinutes(2));
        return view;
    }
}
