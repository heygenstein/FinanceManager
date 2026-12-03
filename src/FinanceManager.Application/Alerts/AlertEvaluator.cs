using System.Globalization;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Alerts;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Alerts;

// Kuralların değerlendirilmesi. Hepsi "static" ve yan etkisiz: veritabanı ya da ağ olmadan test edilir.
public static class AlertEvaluator
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Fiyat kuralları günde en fazla bir kez çalar (anahtar gün içerir).
    // Ertesi gün koşul hâlâ sağlanıyorsa yine bir kez hatırlatır.
    public static AlertMessage? EvaluatePrice(AlertRule rule, MarketQuote quote, DateOnly today)
    {
        if (rule.Threshold is not { } threshold) return null;

        var triggered = rule.Type switch
        {
            AlertType.PriceAbove => quote.Price >= threshold,
            AlertType.PriceBelow => quote.Price <= threshold,
            AlertType.DailyMoveAbove => Math.Abs(quote.ChangePercent) >= threshold,
            _ => false
        };
        if (!triggered) return null;

        var price = Price(quote.Price, quote.Currency);
        var change = $"{(quote.ChangePercent >= 0 ? "▲" : "▼")} %{Math.Abs(quote.ChangePercent).ToString("0.00", Tr)}";
        var (title, body) = rule.Type switch
        {
            AlertType.PriceAbove => ($"{quote.Name} {Price(threshold, quote.Currency)} üstünde",
                $"{quote.Name} şu an {price} ({change}). Alarm eşiği: {Price(threshold, quote.Currency)} üstü."),
            AlertType.PriceBelow => ($"{quote.Name} {Price(threshold, quote.Currency)} altında",
                $"{quote.Name} şu an {price} ({change}). Alarm eşiği: {Price(threshold, quote.Currency)} altı."),
            _ => ($"{quote.Name} günde {change}",
                $"{quote.Name} bugün {change} hareket etti, şu an {price}. Alarm eşiği: ±%{threshold.ToString("0.##", Tr)}.")
        };
        if (quote.IsDelayed) body += " (Fiyat ~15 dk gecikmeli.)";

        return new AlertMessage(title, body, null, $"rule:{rule.Id}:{today:yyyy-MM-dd}");
    }

    // Kural kurulmadan ÖNCEKİ olaylar bildirilmez: aksi halde ilk kurulumda geçmiş bildirimler yağardı.
    public static IEnumerable<AlertMessage> EvaluateDisclosures(AlertRule rule, IEnumerable<(Disclosure Disclosure, bool Watched)> disclosures)
        => disclosures
            .Where(x => x.Watched && x.Disclosure.Importance != DisclosureImportance.Noise && x.Disclosure.PublishedAt >= rule.CreatedAt)
            .Select(x => new AlertMessage(
                $"KAP · {string.Join(", ", x.Disclosure.Codes)} · {x.Disclosure.Subject}",
                x.Disclosure.Summary is { Length: > 0 } s ? $"{x.Disclosure.Company}: {s}" : x.Disclosure.Company,
                x.Disclosure.Url,
                $"kap:{x.Disclosure.Id}"));

    public static IEnumerable<AlertMessage> EvaluateIpo(AlertRule rule, IEnumerable<IpoApplication> applications) => rule.Type switch
    {
        AlertType.IpoApproved => applications
            .Where(a => a.Status == IpoStatus.Approved && a.ApprovedOn is { } on && on >= DateOnly.FromDateTime(rule.CreatedAt.UtcDateTime))
            .Select(a => new AlertMessage(
                $"Halka arz onayı · {a.Company}",
                $"SPK bülteni {a.ApprovalBulletinNo} ({a.ApprovedOn:dd.MM.yyyy}) ile onaylandı. Başvuru: {a.AppliedOn:dd.MM.yyyy}.",
                a.ApprovalBulletinUrl,
                $"ipo-approved:{a.Id}")),
        AlertType.IpoApplication => applications
            .Where(a => a.FirstSeenAt > rule.CreatedAt)
            .Select(a => new AlertMessage(
                $"Yeni halka arz başvurusu · {a.Company}",
                $"SPK başvuru listesine eklendi (başvuru tarihi {a.AppliedOn:dd.MM.yyyy}).",
                null,
                $"ipo-new:{a.Id}")),
        _ => []
    };

    public static string Describe(AlertType type, string? name, decimal? threshold, string currency = "TRY") => type switch
    {
        AlertType.PriceAbove => $"{name} {Price(threshold ?? 0, currency)} üstüne çıkarsa",
        AlertType.PriceBelow => $"{name} {Price(threshold ?? 0, currency)} altına inerse",
        AlertType.DailyMoveAbove => $"{name} günde ±%{(threshold ?? 0).ToString("0.##", Tr)} üzeri hareket ederse",
        AlertType.WatchlistDisclosure => "Takip listemdeki bir şirket KAP'a bildirim yaparsa",
        AlertType.IpoApproved => "SPK bülteninde yeni halka arz onayı çıkarsa",
        AlertType.IpoApplication => "SPK'ya yeni halka arz başvurusu yapılırsa",
        _ => type.ToString()
    };

    // 1'in altındaki fiyatlarda (bazı kripto ve kurlar) 4 ondalık, diğerlerinde 2. Sıfır da 2 ondalık: "₺0,00".
    public static string Price(decimal value, string currency)
    {
        var digits = value != 0 && Math.Abs(value) < 1 ? "N4" : "N2";
        var number = value.ToString(digits, Tr);
        return currency switch { "TRY" => $"₺{number}", "USD" => $"${number}", "EUR" => $"€{number}", _ => number };
    }
}
