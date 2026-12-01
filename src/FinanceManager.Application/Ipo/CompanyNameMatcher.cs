using System.Globalization;
using System.Text;

namespace FinanceManager.Application.Ipo;

// Şirket adlarını farklı kaynaklarda (SPK listesi, bülten PDF'i, KAP) eşleştirmek için.
// PDF'ten çıkan metinde tablo hücreleri karışabilir ("Kayseri Şeker Tarım Ürünleri Lisanslı 30.000.000 ... Depoculuk AŞ"),
// bu yüzden tam ad yerine adın ilk iki ayırt edici kelimesinin yan yana geçmesi aranır.
public static class CompanyNameMatcher
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Ayırt edici olmayan kelimeler: şirket türü ve sık geçen sektör ekleri.
    private static readonly HashSet<string> StopWords =
    [
        "a.ş.", "aş", "a.ş", "as", "anonim", "şirketi", "ve", "ile", "sanayi", "ticaret", "san.", "tic.", "ltd.", "şti.",
    ];

    // "Kisan İnşaat Mühendislik Sanayi ve Ticaret A.Ş." -> ["kisan", "inşaat", "mühendislik"]
    public static IReadOnlyList<string> Tokens(string name)
    {
        var lower = name.ToLower(Tr);
        var cleaned = new StringBuilder(lower.Length);
        foreach (var ch in lower)
            cleaned.Append(char.IsLetterOrDigit(ch) || ch == '.' ? ch : ' ');

        return cleaned.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim('.'))
            .Where(t => t.Length > 0 && !StopWords.Contains(t) && !StopWords.Contains(t + "."))
            .ToList();
    }

    // İki adın aynı şirketi gösterip göstermediği (liste güncellemelerinde yazım farklarına karşı).
    public static string Key(string name) => string.Join(' ', Tokens(name));

    // Metinde şirket geçiyor mu? İlk iki ayırt edici kelime art arda aranır (tek kelimelik adlarda tek kelime).
    public static bool AppearsIn(string companyName, string text)
    {
        var tokens = Tokens(companyName);
        if (tokens.Count == 0) return false;

        var haystack = Tokens(text);
        var needle = tokens.Take(2).ToList();
        if (needle.Count == 1) return haystack.Contains(needle[0]);

        for (var i = 0; i + 1 < haystack.Count; i++)
            if (haystack[i] == needle[0] && haystack[i + 1] == needle[1])
                return true;
        return false;
    }
}
