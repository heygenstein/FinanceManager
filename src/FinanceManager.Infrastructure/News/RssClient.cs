using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FinanceManager.Application.News;
using FinanceManager.Domain.News;

namespace FinanceManager.Infrastructure.News;

public class RssClient(HttpClient http) : INewsFeedSource
{
    public async Task<IReadOnlyList<NewsArticle>> GetAsync(NewsFeed feed, CancellationToken cancellationToken = default)
    {
        await using var stream = await http.GetStreamAsync(feed.Url, cancellationToken);
        var xml = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
        return RssParser.Parse(xml, feed.Source);
    }
}

// RSS 2.0 ayrıştırıcı. Başlık, bağlantı, yayın zamanı, kaynağın verdiği kısa özet ve fotoğraf adresi alınır.
// Haberin tam metni alınmaz; fotoğraf indirilmez, yalnızca adresi saklanır (kaynağından gösterilir).
public static partial class RssParser
{
    public const int MaxSummaryLength = 280;

    private static readonly XNamespace Media = "http://search.yahoo.com/mrss/";
    private static readonly XNamespace Content = "http://purl.org/rss/1.0/modules/content/";

    public static IReadOnlyList<NewsArticle> Parse(XDocument xml, string source)
    {
        return xml.Descendants("item")
            .Select(item =>
            {
                var description = (string?)item.Element("description") ?? "";
                return new NewsArticle
                {
                    Source = source,
                    Title = CleanTitle((string?)item.Element("title") ?? ""),
                    Url = ((string?)item.Element("link") ?? (string?)item.Element("guid") ?? "").Trim(),
                    Summary = Summary(description),
                    ImageUrl = Image(item, description),
                    // UTC'ye çevir: PostgreSQL "timestamptz" sütununa Npgsql yalnızca UTC yazar.
                    PublishedAt = (ParseDate((string?)item.Element("pubDate")) ?? DateTimeOffset.UtcNow).ToUniversalTime()
                };
            })
            .Where(a => a.Title.Length > 0 && Uri.TryCreate(a.Url, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http")
            .Select(a => { a.Title = a.Title.Length > 400 ? a.Title[..400] : a.Title; return a; })
            .ToList();
    }

    // "&#39;" gibi HTML varlıklarını çöz, fazla boşlukları sadeleştir.
    public static string CleanTitle(string raw) => Spaces().Replace(WebUtility.HtmlDecode(raw), " ").Trim();

    // Açıklamadaki HTML etiketlerini at, varlıkları çöz, kısalt. Boşsa null.
    public static string? Summary(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var text = Spaces().Replace(WebUtility.HtmlDecode(Tags().Replace(html, " ")), " ").Trim();
        if (text.Length < 20) return null;
        if (text.Length <= MaxSummaryLength) return text;

        // Kelimenin ortasından kesme: son boşluğa kadar al.
        var cut = text[..MaxSummaryLength];
        var lastSpace = cut.LastIndexOf(' ');
        return (lastSpace > MaxSummaryLength / 2 ? cut[..lastSpace] : cut).TrimEnd(',', '.', ';', ':') + "…";
    }

    // Fotoğraf dört biçimde gelebilir: <enclosure type="image/...">, <media:content>, <media:thumbnail>
    // ya da açıklamanın içindeki ilk <img>. Yalnızca https adresler alınır.
    public static string? Image(XElement item, string description)
    {
        var candidates = new List<string?>
        {
            item.Elements("enclosure").FirstOrDefault(e => ((string?)e.Attribute("type") ?? "image").StartsWith("image"))?.Attribute("url")?.Value,
            // Birden çok boyut varsa en genişi (The Guardian: 140 ve 460 piksel).
            item.Elements(Media + "content")
                .Where(e => ((string?)e.Attribute("medium") ?? (string?)e.Attribute("type") ?? "image").StartsWith("image"))
                .OrderByDescending(e => int.TryParse((string?)e.Attribute("width"), out var width) ? width : 0)
                .FirstOrDefault()?.Attribute("url")?.Value,
            item.Elements(Media + "thumbnail").FirstOrDefault()?.Attribute("url")?.Value,
            item.Descendants(Media + "content").FirstOrDefault()?.Attribute("url")?.Value,
            ImgSrc().Match(description) is { Success: true } m ? m.Groups[1].Value : null,
            ImgSrc().Match((string?)item.Element(Content + "encoded") ?? "") is { Success: true } c ? c.Groups[1].Value : null,
        };

        return candidates
            .Select(u => u is null ? null : WebUtility.HtmlDecode(u).Trim())
            .FirstOrDefault(u => u is not null && u.Length < 600 && Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme == "https");
    }

    // RFC 822 tarihleri: "Tue, 01 Dec 2026 20:26:00 +0300" veya "... GMT".
    public static DateTimeOffset? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = value.Trim();
        text = text.EndsWith(" GMT", StringComparison.OrdinalIgnoreCase) || text.EndsWith(" UT", StringComparison.OrdinalIgnoreCase)
            ? text[..text.LastIndexOf(' ')] + " +00:00"
            : NumericOffset().Replace(text, "$1$2:$3");   // +0300 -> +03:00

        string[] formats = ["ddd, dd MMM yyyy HH:mm:ss zzz", "ddd, d MMM yyyy HH:mm:ss zzz", "dd MMM yyyy HH:mm:ss zzz", "ddd, dd MMM yyyy HH:mm zzz"];
        return DateTimeOffset.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result
            : DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out result) ? result : null;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"<img[^>]+src\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ImgSrc();

    [GeneratedRegex(@"([+-])(\d{2})(\d{2})$")]
    private static partial Regex NumericOffset();
}
