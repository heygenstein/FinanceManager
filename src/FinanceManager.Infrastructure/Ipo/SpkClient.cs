using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using FinanceManager.Application.Ipo;
using UglyToad.PdfPig;

namespace FinanceManager.Infrastructure.Ipo;

// SPK'nın herkese açık sayfaları: ilk halka arz başvuru listesi ve haftalık bültenler. Resmî kaynak, ücretsiz.
public class SpkClient(HttpClient http) : ISpkSource
{
    private const int MaxPdfBytes = 20 * 1024 * 1024;

    public async Task<IReadOnlyList<PendingApplication>> GetPendingApplicationsAsync(CancellationToken cancellationToken = default)
    {
        var html = await http.GetStringAsync("istatistikler/basvurular/ilk-halka-arz-basvurusu", cancellationToken);
        return SpkParser.ParsePendingApplications(html);
    }

    public async Task<IReadOnlyList<BulletinLink>> GetBulletinLinksAsync(int year, CancellationToken cancellationToken = default)
    {
        var html = await http.GetStringAsync($"spk-bultenleri/{year}-yili-spk-bultenleri", cancellationToken);
        return SpkParser.ParseBulletinLinks(html, year, http.BaseAddress!);
    }

    public async Task<BulletinApprovals?> GetBulletinApprovalsAsync(BulletinLink link, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync(link.Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaxPdfBytes) return null;

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (bytes.Length > MaxPdfBytes) return null;

        // Sadece ilk 3 sayfa: onaylar bölümü bültenin başındadır.
        using var pdf = PdfDocument.Open(bytes);
        var text = string.Join(" ", pdf.GetPages().Take(3).Select(p => string.Join(" ", p.GetWords().Select(w => w.Text))));
        return SpkParser.ParseBulletinApprovals(text, link.No);
    }
}

public static partial class SpkParser
{
    // Tablo satırları: sıra no | şirket adı | başvuru tarihi (dd.MM.yyyy)
    public static IReadOnlyList<PendingApplication> ParsePendingApplications(string html)
    {
        var document = new HtmlParser().ParseDocument(html);
        var result = new List<PendingApplication>();

        foreach (var row in document.QuerySelectorAll("table tr"))
        {
            var cells = row.QuerySelectorAll("td").Select(c => Spaces().Replace(c.TextContent, " ").Trim()).ToList();
            if (cells.Count < 3) continue;

            var name = cells[^2];
            var dateText = cells[^1];
            if (name.Length < 3 || !DateOnly.TryParseExact(dateText, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                continue;   // başlık satırı ya da bozuk satır

            result.Add(new PendingApplication(name, date));
        }
        return result;
    }

    // Bağlantılar: https://spk.gov.tr/data/<id>/2026-87-.pdf -> No = "2026/87". En yeni önce.
    public static IReadOnlyList<BulletinLink> ParseBulletinLinks(string html, int year, Uri baseAddress)
    {
        var document = new HtmlParser().ParseDocument(html);
        var pattern = new Regex($@"/data/[^/]+/{year}-(\d+)[^/]*\.pdf$", RegexOptions.IgnoreCase);

        return document.QuerySelectorAll("a[href]")
            .Select(a => a.GetAttribute("href") ?? "")
            .Select(href => (Href: href, Match: pattern.Match(href)))
            .Where(x => x.Match.Success)
            .Select(x => (Number: int.Parse(x.Match.Groups[1].Value, CultureInfo.InvariantCulture), Url: new Uri(baseAddress, x.Href).AbsoluteUri))
            .DistinctBy(x => x.Number)
            .OrderByDescending(x => x.Number)
            .Select(x => new BulletinLink($"{year}/{x.Number}", x.Url))
            .ToList();
    }

    // Bülten başlığından tarih, "A. İZAHNAME / İHRAÇ BELGESİ ONAYLANAN ..." bölümünden onaylar.
    // Bölüm, bir sonraki ana başlıkta ("B. ...") biter; sonrasındaki kişi adları içeren kısımlara bakılmaz.
    public static BulletinApprovals? ParseBulletinApprovals(string text, string fallbackNo)
    {
        var header = Header().Match(text);
        if (!header.Success) return null;

        var no = header.Groups[1].Value;
        var date = DateOnly.ParseExact(header.Groups[2].Value, "dd/MM/yyyy", CultureInfo.InvariantCulture);

        var start = text.IndexOf("A. İZAHNAME", StringComparison.Ordinal);
        if (start < 0) return new BulletinApprovals(no.Length > 0 ? no : fallbackNo, date, "", false);

        var end = NextSection().Match(text, start + 3);
        var section = end.Success ? text[start..end.Index] : text[start..];

        var hasShares = section.Contains("Pay İhraç", StringComparison.OrdinalIgnoreCase)
                        || section.Contains("Halka Arz", StringComparison.OrdinalIgnoreCase);
        return new BulletinApprovals(no, date, section, hasShares);
    }

    [GeneratedRegex(@"BÜLTENİ\s+(\d{4}/\d+)\s+(\d{2}/\d{2}/\d{4})")]
    private static partial Regex Header();

    [GeneratedRegex(@"\s[B-Z]\.\s+[A-ZÇĞİÖŞÜ]{3,}")]
    private static partial Regex NextSection();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
