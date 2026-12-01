using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using FinanceManager.Application.News;
using FinanceManager.Domain.News;

namespace FinanceManager.Infrastructure.News;

// KAP'ın kendi web sitesinin kullandığı (resmî olarak belgelenmemiş) arama uç noktası.
// Kişisel, düşük sıklıklı kullanım içindir: 5 dakikada bir tek istek. Ticari kullanım için
// MKK'nın lisanslı "KAP Veri Yayın Servisi" gerekir.
public class KapClient(HttpClient http) : IDisclosureSource
{
    public async Task<IReadOnlyList<Disclosure>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        using var response = await http.PostAsJsonAsync("tr/api/disclosure/members/byCriteria",
            new { fromDate = day, toDate = day }, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return KapParser.Parse(json.RootElement);
    }
}

public static class KapParser
{
    // KAP saatleri İstanbul saatiyle gelir: "01.12.2026 21:53:33". Türkiye yıl boyu UTC+3.
    private static readonly TimeSpan Istanbul = TimeSpan.FromHours(3);

    public static IReadOnlyList<Disclosure> Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Array) return [];

        var result = new List<Disclosure>();
        foreach (var item in root.EnumerateArray())
        {
            if (!item.TryGetProperty("disclosureIndex", out var index) || index.ValueKind != JsonValueKind.Number) continue;
            if (!DateTime.TryParseExact(Text(item, "publishDate"), "dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
                continue;

            var subject = Text(item, "subject").Trim();
            var summary = Text(item, "summary").Trim();
            result.Add(new Disclosure
            {
                Id = index.GetInt64(),
                // PostgreSQL "timestamptz" sütununa Npgsql yalnızca UTC yazar; aynı an, UTC olarak.
                PublishedAt = new DateTimeOffset(local, Istanbul).ToUniversalTime(),
                Company = TurkishText.ToTitle(Text(item, "kapTitle")),
                StockCodes = Text(item, "stockCodes").Trim(),
                Subject = Truncate(subject, 300),
                Summary = summary.Length == 0 ? null : Truncate(summary, 1000),
                DisclosureClass = Text(item, "disclosureClass"),
                Importance = DisclosureClassifier.Classify(subject)
            });
        }
        return result;
    }

    private static string Text(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}

public static class TurkishText
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Kısaltmalar büyük harf kalsın.
    private static readonly HashSet<string> KeepUpper = new(StringComparer.Ordinal)
    {
        "A.Ş.", "T.A.Ş.", "AŞ", "GYO", "BYF", "BIST", "KAP", "MKK", "TCMB", "SPK", "ŞTİ.", "LTD.", "A.O.", "T.C.", "ABD", "AB", "İMKB"
    };

    // Bağlaçlar cümle içinde küçük harf kalsın: "Çelik Hasır ve Çit".
    private static readonly HashSet<string> KeepLower = new(StringComparer.Ordinal) { "VE", "İLE", "VEYA" };

    // "KORDSA TEKNİK TEKSTİL A.Ş." -> "Kordsa Teknik Tekstil A.Ş." (Türkçe i/İ kurallarıyla)
    public static string ToTitle(string upper)
    {
        var words = upper.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', words.Select((word, index) =>
        {
            var key = word.ToUpper(Tr);
            if (KeepUpper.Contains(key)) return key;
            var lower = word.ToLower(Tr);
            if (index > 0 && KeepLower.Contains(key)) return lower;
            return char.ToUpper(lower[0], Tr) + lower[1..];
        }));
    }
}
