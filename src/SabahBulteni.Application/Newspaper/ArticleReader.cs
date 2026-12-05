using SabahBulteni.Application.News;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace SabahBulteni.Application.Newspaper;

// Gazetede tıklanan haberin tamamını getirir ve gerekirse çevirir. Metin veritabanına yazılmaz;
// yalnızca bellekte birkaç saat tutulur. Yalnızca haber akışlarından gelmiş adresler okunur.
public class ArticleReader(INewsRepository news, IArticleFetcher fetcher, ITranslator translator, IMemoryCache cache, ILogger<ArticleReader> logger)
{
    // Bundan kısa metin "tam haber" sayılmaz (abonelik duvarı, video ya da galeri sayfası).
    public const int MinimumTextLength = 600;
    public const int MaxBlocks = 80;

    public const int MaxSourcesTried = 4;
    public const int StoriesPrepared = 20;

    // Önceden okunacak haberler, gazetedeki sırasıyla: önce ön sayfa (manşet ve bölümlerden seçmeler),
    // sonra her sayfanın manşeti ve ilk üç haberi. Fırsatlar zaten Türkçe ve kısa; hızlı açılır.
    public static IReadOnlyList<Story> StoriesToPrepare(NewspaperEdition edition)
        => edition.Pages
            .Where(p => p.Section != "deals")
            .SelectMany(p => new[] { p.Lead }.Concat(p.Stories.Take(p.Section == "front" ? 8 : 3)))
            .OfType<Story>()
            .DistinctBy(s => s.Url)
            .Take(StoriesPrepared)
            .ToList();

    // Okunan ve çevrilen metin 6 saat bellekte kalır; her senkronda yalnızca yeni haberler okunur.
    public async Task<int> PrepareAsync(NewspaperEdition edition, CancellationToken cancellationToken = default)
    {
        var ready = 0;
        foreach (var story in StoriesToPrepare(edition))
        {
            try
            {
                var view = await ReadStoryAsync([story.Url, .. story.Sources.Select(s => s.Url)], cancellationToken);
                if (view?.Complete == true) ready++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogDebug(ex, "Haber önceden okunamadı");
            }
        }
        logger.LogInformation("Gazetenin öne çıkan haberlerinden {Ready} tanesi okunmaya hazır", ready);
        return ready;
    }

    // Aynı haberi birden çok kaynak verdiyse sırayla dener: biri abonelik duvarlıysa (FT) ya da okunamıyorsa
    // metin diğerinden alınır. Hiçbiri tam değilse ilk okunabilen sonucu (özetiyle) döner.
    public async Task<ArticleView?> ReadStoryAsync(IReadOnlyList<string> urls, CancellationToken cancellationToken = default)
    {
        ArticleView? first = null;
        foreach (var url in urls.Distinct().Take(MaxSourcesTried))
        {
            var view = await ReadAsync(url, cancellationToken);
            if (view is null) continue;
            if (view.Complete) return view;
            first ??= view;
        }
        return first;
    }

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
