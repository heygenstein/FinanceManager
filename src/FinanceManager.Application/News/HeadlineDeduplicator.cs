using System.Globalization;
using System.Text;

namespace FinanceManager.Application.News;

// Aynı haber birden çok kaynaktan gelir ("Avrupa'nın en yoğun 10 havalimanından 3'ü Türkiye'de" AA, Dünya ve TRT'de).
// Başlıklar sadeleştirilip ilk birkaç kelimesi karşılaştırılır; aynıysa yalnızca ilki (en yenisi) kalır.
public static class HeadlineDeduplicator
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private const int SignatureWords = 5;

    public static string Signature(string title)
    {
        var letters = new StringBuilder(title.Length);
        foreach (var ch in title.ToLower(Tr))
            letters.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        return string.Join(' ', letters.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(SignatureWords));
    }

    public static IReadOnlyList<NewsView> Distinct(IEnumerable<NewsView> news)
    {
        var seen = new HashSet<string>();
        return news.Where(n => seen.Add(Signature(n.Title))).ToList();
    }
}
