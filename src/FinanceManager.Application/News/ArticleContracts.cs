namespace FinanceManager.Application.News;

// Haberin tamamını kaynağın sayfasından okur (Infrastructure uygular).
public interface IArticleFetcher
{
    // Ana metni paragraflar halinde döner. Sayfa okunamazsa null.
    Task<FetchedArticle?> FetchAsync(string url, CancellationToken cancellationToken = default);

    // Yalnızca sayfanın kapak fotoğrafı (og:image). Akışı fotoğraf vermeyen haberler için.
    Task<string?> FetchImageAsync(string url, CancellationToken cancellationToken = default);
}

public record FetchedArticle(string? ImageUrl, string? Byline, IReadOnlyList<ArticleBlock> Blocks);

// Kind: "p" paragraf, "h" ara başlık, "li" madde, "quote" alıntı. Yalnızca düz metin; HTML taşınmaz.
public record ArticleBlock(string Kind, string Text);

public record ArticleView(
    string Url,
    string Source,
    string Title,
    string? OriginalTitle,
    string? Summary,
    DateTimeOffset PublishedAt,
    string? ImageUrl,
    string? Byline,
    IReadOnlyList<ArticleBlock> Blocks,
    bool Complete,      // metnin tamamı okunabildi mi (abonelik duvarı, video sayfası vb. değilse)
    bool Translated,    // yabancı haber Türkçeye çevrildi mi
    bool NeedsTranslation);
