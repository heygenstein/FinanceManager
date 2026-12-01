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

// RSS 2.0 ayrıştırıcı. Sadece başlık, bağlantı ve yayın zamanı alınır (haberin metni alınmaz).
public static partial class RssParser
{
    public static IReadOnlyList<NewsArticle> Parse(XDocument xml, string source)
    {
        return xml.Descendants("item")
            .Select(item => new NewsArticle
            {
                Source = source,
                Title = CleanTitle((string?)item.Element("title") ?? ""),
                Url = ((string?)item.Element("link") ?? (string?)item.Element("guid") ?? "").Trim(),
                // UTC'ye çevir: PostgreSQL "timestamptz" sütununa Npgsql yalnızca UTC yazar.
                PublishedAt = (ParseDate((string?)item.Element("pubDate")) ?? DateTimeOffset.UtcNow).ToUniversalTime()
            })
            .Where(a => a.Title.Length > 0 && Uri.TryCreate(a.Url, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http")
            .Select(a => { a.Title = a.Title.Length > 400 ? a.Title[..400] : a.Title; return a; })
            .ToList();
    }

    // "&#39;" gibi HTML varlıklarını çöz, fazla boşlukları sadeleştir.
    public static string CleanTitle(string raw) => Spaces().Replace(WebUtility.HtmlDecode(raw), " ").Trim();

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

    [GeneratedRegex(@"([+-])(\d{2})(\d{2})$")]
    private static partial Regex NumericOffset();
}
