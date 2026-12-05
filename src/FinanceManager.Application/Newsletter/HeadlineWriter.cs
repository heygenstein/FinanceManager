using System.Globalization;
using FinanceManager.Application.Market;

namespace FinanceManager.Application.Newsletter;

// Günün manşeti ve piyasa paragrafı: yalnızca gerçek veriden, sabit cümle kalıplarıyla (yapay zekâ yok, uydurma yok).
// Ön sayfadaki TypeScript sürümüyle (src/lib/headline.ts) aynı kurallar.
public static class HeadlineWriter
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static string Pct(decimal value) => $"%{Math.Abs(value).ToString("0.0", Tr)}";

    public static string Headline(IReadOnlyList<MarketQuote> quotes)
    {
        if (quotes.Count == 0) return "Piyasa verileri bekleniyor";

        var bist = quotes.FirstOrDefault(q => q.Symbol == "XU100.IS");
        var first = "Piyasalarda karışık bir gün";
        if (bist is not null)
        {
            var c = bist.ChangePercent;
            first = c switch
            {
                >= 1.5m => $"Borsa güçlü yükselişte: BIST 100 {Pct(c)} yukarıda",
                >= 0.3m => "Borsa yükselişte",
                <= -1.5m => $"Borsada sert satış: BIST 100 {Pct(c)} aşağıda",
                <= -0.3m => "Borsa satış baskısı altında",
                _ => "Borsa yatay seyrediyor"
            };
        }

        // İkinci cümle: borsa dışındaki en büyük hareket.
        var mover = quotes.Where(q => q.Symbol != "XU100.IS").OrderByDescending(q => Math.Abs(q.ChangePercent)).FirstOrDefault();
        if (mover is null || Math.Abs(mover.ChangePercent) < 0.3m) return first;

        var verb = mover.ChangePercent > 0 ? "değer kazandı" : "değer kaybetti";
        return $"{first}; {InSentence(mover.Name)} {Pct(mover.ChangePercent)} {verb}";
    }

    public static string? Paragraph(IReadOnlyList<MarketQuote> quotes, bool bistOpen)
    {
        if (quotes.Count == 0) return null;
        MarketQuote? Find(string symbol) => quotes.FirstOrDefault(q => q.Symbol == symbol);
        string Num(decimal v, int digits = 2) => v.ToString("N" + digits, Tr);
        string Move(MarketQuote q) => $"{Pct(q.ChangePercent)} {(q.ChangePercent >= 0 ? "artışla" : "düşüşle")}";

        var parts = new List<string>();
        if (Find("XU100.IS") is { } bist)
            parts.Add(bistOpen
                ? $"BIST 100 seansta {Move(bist)} {Num(bist.Price)} puandan işlem görüyor."
                : $"BIST 100 son seansı {Move(bist)} {Num(bist.Price)} puandan kapattı.");
        if (Find("USDTRY=X") is { } usd && Find("EURTRY=X") is { } eur)
            parts.Add($"Dolar {Num(usd.Price, 4)} TL, euro {Num(eur.Price, 4)} TL seviyesinde.");
        if (Find("GRAM-ALTIN") is { } gram && Find("GC=F") is { } ons)
            parts.Add($"Gram altın {Move(gram)} {Num(gram.Price)} TL'de; ons {Num(ons.Price)} dolar.");
        if (Find("BTC-USD") is { } btc)
            parts.Add($"Kripto tarafında Bitcoin {Move(btc)} {Num(btc.Price, 0)} dolardan işlem görüyor.");
        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    // Borsa İstanbul pay piyasası seansı: hafta içi 10:00–18:10 (İstanbul saati).
    public static bool IsBistOpen(DateTimeOffset istanbulTime)
        => istanbulTime.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
           && istanbulTime.TimeOfDay >= new TimeSpan(10, 0, 0) && istanbulTime.TimeOfDay < new TimeSpan(18, 10, 0);

    // "Brent Petrol" -> "Brent petrol", "Gram Altın" -> "gram altın": cümle içinde doğal dursun.
    private static string InSentence(string name)
    {
        string[] lowerable = ["Gram", "Ons", "Dolar", "Euro"];
        var words = name.Split(' ');
        var head = lowerable.Contains(words[0]) ? words[0].ToLower(Tr) : words[0];
        return string.Join(' ', [head, .. words.Skip(1).Select(w => w.ToLower(Tr))]);
    }
}
