using System.Globalization;
using System.Net;
using System.Xml.Linq;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Market;

namespace FinanceManager.Infrastructure.Market;

// TCMB gösterge kurları: resmî, ücretsiz, anahtarsız. Her iş günü için ayrı bir XML dosyası:
// https://www.tcmb.gov.tr/kurlar/202611/27112026.xml  (yyyyMM/ddMMyyyy.xml)
// Hafta sonu, resmî tatil ya da henüz yayımlanmamış gün için 404 döner.
public class TcmbRatesClient(HttpClient http) : ITcmbRatesSource
{
    public async Task<TcmbBulletin?> GetBulletinAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var url = $"{date:yyyyMM}/{date:ddMMyyyy}.xml";
        using var response = await http.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var xml = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
        return TcmbXmlParser.Parse(xml);
    }
}

// Ayrıştırma ayrı ve "static": ağdan bağımsız, örnek XML ile test edilebilir.
public static class TcmbXmlParser
{
    public static TcmbBulletin Parse(XDocument xml)
    {
        var root = xml.Root ?? throw new FormatException("TCMB XML'i boş.");
        // Kök: <Tarih_Date Tarih="01.12.2026" Date="12/01/2026" Bulten_No="2026/226">
        var date = DateOnly.ParseExact((string?)root.Attribute("Tarih") ?? "", "dd.MM.yyyy", CultureInfo.InvariantCulture);
        var bulletinNo = (string?)root.Attribute("Bulten_No") ?? "";

        var rates = root.Elements("Currency")
            .Select(c => new TcmbRate
            {
                Date = date,
                CurrencyCode = (string?)c.Attribute("CurrencyCode") ?? (string?)c.Attribute("Kod") ?? "",
                Name = Capitalize(((string?)c.Element("Isim") ?? "").Trim()),
                Unit = int.TryParse((string?)c.Element("Unit"), out var unit) ? unit : 1,
                ForexBuying = ParseDecimal(c.Element("ForexBuying")),
                ForexSelling = ParseDecimal(c.Element("ForexSelling")),
                BanknoteBuying = ParseDecimal(c.Element("BanknoteBuying")),
                BanknoteSelling = ParseDecimal(c.Element("BanknoteSelling")),
                BulletinNo = bulletinNo
            })
            // XDR (Özel Çekme Hakkı) gibi alış/satışı olmayan satırları alma.
            .Where(r => r.CurrencyCode.Length == 3 && (r.ForexBuying is not null || r.ForexSelling is not null))
            .ToList();

        return new TcmbBulletin(date, bulletinNo, rates);
    }

    // Kurlar noktalı ondalıkla gelir ("50.7466"); boş etiket <BanknoteBuying/> null demektir.
    private static decimal? ParseDecimal(XElement? element)
        => decimal.TryParse(element?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;

    // "ABD DOLARI" -> "ABD Doları" (kısaltmalar büyük kalsın)
    private static string Capitalize(string upper)
    {
        var tr = new CultureInfo("tr-TR");
        return string.Join(' ', upper.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word =>
            word.Length <= 3 ? word : word[0] + word[1..].ToLower(tr)));
    }
}
