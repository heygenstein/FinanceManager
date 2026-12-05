using System.Globalization;
using System.Text.RegularExpressions;

namespace SabahBulteni.Application.News;

// Haber akışlarında gazeteye yakışmayan başlıklar da gelir: "CANLI İZLE şifresiz", "TV yayın akışı",
// "...nasıl yapılır?" gibi arama motoru için yazılmış içerikler. Bunlar gazeteye alınmaz.
public static partial class HeadlineQuality
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static readonly string[] JunkPhrases =
    [
        "canlı izle", "şifresiz", "hangi kanalda", "yayın akışı", "nasıl yapılır", "nasıl alınır", "nasıl izlenir",
        "sorgulama", "sorgula", "burç yorum", "namaz vakti", "iftar vakti", "sahur vakti", "ezan vakti",
        "çekiliş sonuç", "sonuçları açıklandı mı", "ne zaman yatacak", "kaç gün kaldı", "maç özeti izle",
        "hangi gün", "kaçta başlayacak", "nöbetçi eczane", "altın fiyatları canlı", "döviz kurları canlı",
        // İngilizce kaynaklardaki reklam/arama motoru içerikleri
        "coupon code", "promo code", "discount code", "coupons:", "best deals", "deals of the day", "sponsored",
    ];

    public static bool IsJunk(string title)
    {
        var lower = title.ToLower(Tr);
        return title.Length < 12 || JunkPhrases.Any(lower.Contains) || GuideOrShopping().IsMatch(title);
    }

    // İngilizce teknoloji sitelerinin rehber ve alışveriş yazıları: haber değil.
    // "How to access...", "The best laptops", "Thermal pads vs. thermal paste", "Gift guide", "Deals:".
    [GeneratedRegex(@"^(how to|the best|best\s|our favou?rite|\d+ best|where to buy|what('s| is| are) (a|an|the)\s)|\bexplained\b|\bvs\.?\s.+\bdifference\b|gift guide|^deals?:|\bdeals? (on|for)\b|\bpromo\b", RegexOptions.IgnoreCase)]
    private static partial Regex GuideOrShopping();

    // "SON DAKİKA | ...", "Son dakika: ..." gibi önekleri kaldırır; tamamı büyük harf başlıkları cümle düzenine çevirir.
    public static string Clean(string title)
    {
        var cleaned = BreakingPrefix().Replace(title.Trim(), "").Trim();
        if (cleaned.Length == 0) cleaned = title.Trim();

        var letters = cleaned.Where(char.IsLetter).ToList();
        var mostlyUpper = letters.Count > 8 && letters.Count(char.IsUpper) > letters.Count * 0.8;
        if (mostlyUpper)
        {
            var lower = cleaned.ToLower(Tr);
            cleaned = char.ToUpper(lower[0], Tr) + lower[1..];
        }
        return cleaned;
    }

    [GeneratedRegex(@"^(son\s+dak[iİı]ka|fla[şs]|s[ıI]cak\s+geli[şs]me)\s*[!:|\-–—]+\s*", RegexOptions.IgnoreCase)]
    private static partial Regex BreakingPrefix();
}
