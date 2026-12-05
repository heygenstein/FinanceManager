using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using SabahBulteni.Application.News;
using Microsoft.Extensions.Logging;

namespace SabahBulteni.Infrastructure.News;

// Haber sayfasını indirir ve SmartReader (Readability'nin C# sürümü) ile ana metni ayıklar.
// Sonuç yalnızca düz metin paragraflardır: sayfanın HTML'i, betikleri ve reklamları arayüze taşınmaz.
public partial class ArticleFetcher(HttpClient http, ILogger<ArticleFetcher> logger) : IArticleFetcher
{
    private const int MaxPageBytes = 4_000_000;
    private const int MaxHeadBytes = 400_000;   // og:image <head> içindedir; sayfanın tamamı gerekmez

    public async Task<FetchedArticle?> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        var html = await GetHtmlAsync(url, MaxPageBytes, cancellationToken);
        if (html is null) return null;

        var article = new SmartReader.Reader(url, html).GetArticle();
        var image = HttpsOrNull(article.FeaturedImage) ?? OgImage(html);
        return article.IsReadable
            ? new FetchedArticle(image, Byline(article.Byline), Blocks(article.Content))
            : new FetchedArticle(image, null, []);
    }

    public async Task<string?> FetchImageAsync(string url, CancellationToken cancellationToken = default)
        => await GetHtmlAsync(url, MaxHeadBytes, cancellationToken) is { } html ? OgImage(html) : null;

    // Readability'nin çıkardığı HTML'i sırasıyla paragraf, ara başlık, madde ve alıntılara böler.
    public static IReadOnlyList<ArticleBlock> Blocks(string? contentHtml)
    {
        if (string.IsNullOrWhiteSpace(contentHtml)) return [];
        var document = new HtmlParser().ParseDocument(contentHtml);
        var blocks = new List<ArticleBlock>();
        foreach (var element in document.QuerySelectorAll("p, h2, h3, h4, li, blockquote, figcaption"))
        {
            // İç içe olanlardan yalnızca dıştaki alınır (<blockquote><p>, <li><p>).
            if (element.Ancestors<IElement>().Any(a => a.LocalName is "blockquote" or "li" or "figcaption")) continue;
            if (element.LocalName == "figcaption") continue;   // fotoğraf altı yazıları metni böler

            var text = Clean(element.TextContent);
            if (text is null || text.Length < 2) continue;
            if (text.Length < 120 && PhotoCredit().IsMatch(text)) continue;   // "Matthew G Eddy/Shutterstock"
            if (text.Length < 60 && NameSlashOutlet().IsMatch(text)) continue;  // "Mat Smith/Engadget"
            var kind = element.LocalName switch
            {
                "h2" or "h3" or "h4" => "h",
                "li" => "li",
                "blockquote" => "quote",
                _ => "p",
            };
            if (blocks.Count > 0 && blocks[^1].Text == text) continue;
            blocks.Add(new ArticleBlock(kind, text));
        }
        return blocks;
    }

    public static string? OgImage(string html)
    {
        foreach (Match meta in MetaTag().Matches(html))
        {
            var tag = meta.Value;
            if (!OgImageName().IsMatch(tag)) continue;
            var content = ContentAttribute().Match(tag);
            if (content.Success && HttpsOrNull(WebUtility.HtmlDecode(content.Groups[2].Value)) is { } url) return url;
        }
        return null;
    }

    private async Task<string?> GetHtmlAsync(string url, int maxBytes, CancellationToken cancellationToken)
    {
        if (!IsPublicWebAddress(url)) return null;
        try
        {
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            var mediaType = response.Content.Headers.ContentType?.MediaType ?? "text/html";
            if (!mediaType.Contains("html")) return null;   // PDF, resim, video

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new byte[maxBytes];
            var total = 0;
            int read;
            while (total < maxBytes && (read = await stream.ReadAsync(buffer.AsMemory(total, maxBytes - total), cancellationToken)) > 0)
                total += read;

            var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"');
            var encoding = Encoding.UTF8;
            try { if (!string.IsNullOrEmpty(charset)) encoding = Encoding.GetEncoding(charset); } catch (ArgumentException) { }
            return encoding.GetString(buffer, 0, total);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug(ex, "Haber sayfası okunamadı: {Host}", new Uri(url).Host);
            return null;
        }
    }

    // Akıştan gelen adresler bile yerel ağa yönlendirilemez (localhost, 192.168.x.x vb.).
    private static bool IsPublicWebAddress(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")) return false;
        if (uri.IsLoopback || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)) return false;
        if (!IPAddress.TryParse(uri.Host, out var ip)) return true;
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return !(ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal);
        var b = ip.GetAddressBytes();
        return !(b[0] is 10 or 127 or 0 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254));
    }

    // "By Jane Doe" -> "Jane Doe"; yalnızca "By" ya da çok uzun (paragraf sanılmış) yazar satırı gösterilmez.
    public static string? Byline(string? byline)
    {
        var text = Clean(byline);
        if (text is null) return null;
        if (text.StartsWith("by ", StringComparison.OrdinalIgnoreCase)) text = text[3..].Trim();
        return text.Length is < 3 or > 80 || text.Equals("by", StringComparison.OrdinalIgnoreCase) ? null : text;
    }

    private static string? HttpsOrNull(string? url)
        => url is { Length: < 600 } && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == "https" ? uri.ToString() : null;

    private static string? Clean(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : Whitespace().Replace(text, " ").Trim();

    [GeneratedRegex(@"(Getty Images|Shutterstock|Reuters|AP Photo|AFP|Bloomberg via|Image credit|Photo(graph)? by|Photo:|Credit:|Anadolu Ajansı|\bİHA\b|\bDHA\b)", RegexOptions.IgnoreCase)]
    private static partial Regex PhotoCredit();

    // Fotoğraf altı künyesi: "Mat Smith/Engadget", "J. Doe / Getty" (cümle değil: nokta, virgül yok).
    [GeneratedRegex(@"^[\p{L}][\p{L}.'\- ]{1,40}\s?/\s?[\p{L}][\p{L}.&'\- ]{1,30}$")]
    private static partial Regex NameSlashOutlet();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex MetaTag();

    [GeneratedRegex(@"(property|name)\s*=\s*[""'](og:image(:secure_url|:url)?|twitter:image(:src)?)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex OgImageName();

    [GeneratedRegex(@"content\s*=\s*([""'])(.*?)\1", RegexOptions.IgnoreCase)]
    private static partial Regex ContentAttribute();
}
