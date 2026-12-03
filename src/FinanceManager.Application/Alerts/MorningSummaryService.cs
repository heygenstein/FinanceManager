using System.Globalization;
using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.Alerts;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Alerts;

public record SummarySection(string Heading, IReadOnlyList<string> Lines);

// Her sabah gönderilen özet: piyasalar, takip listesi, KAP, halka arz ve hesap defteri.
// Uygulamanın bildirim kutusuna yazılır; Telegram ayarlıysa telefona da gider.
public class MorningSummaryService(
    IMarketDataProvider market,
    WatchlistService watchlist,
    IDisclosureRepository disclosures,
    IIpoRepository ipo,
    ITransactionRepository transactions,
    INotificationRepository notifications,
    NotificationDispatcher dispatcher,
    TimeProvider time)
{
    private static readonly CultureInfo Tr = new("tr-TR");
    public static readonly TimeOnly SendAfter = new(8, 30);

    public async Task<(string Title, IReadOnlyList<SummarySection> Sections)> BuildAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var local = time.GetLocalNow();
        var today = DateOnly.FromDateTime(local.DateTime);
        var sections = new List<SummarySection>();

        var quotes = await market.GetOverviewQuotesAsync(cancellationToken);
        if (quotes.Count > 0)
            sections.Add(new("Piyasalar", quotes.Select(q => $"{q.Name}: {Price(q)} {Change(q.ChangePercent)}").ToList()));

        var watched = (await watchlist.GetAsync(cancellationToken)).Where(w => w.Quote is not null).ToList();
        if (watched.Count > 0)
            sections.Add(new("Takip listem", watched
                .OrderByDescending(w => Math.Abs(w.Quote!.ChangePercent))
                .Take(5)
                .Select(w => $"{w.Name}: {Price(w.Quote!)} {Change(w.Quote!.ChangePercent)}")
                .ToList()));

        var codes = watched.Select(w => w.Symbol).Where(s => s.EndsWith(".IS")).Select(s => s[..^3]).ToHashSet();
        var lastDay = await disclosures.GetSinceAsync(now.AddDays(-1), DisclosureImportance.Normal, cancellationToken);
        var mine = lastDay.Where(d => d.Codes.Any(codes.Contains)).ToList();
        var important = lastDay.Count(d => d.Importance == DisclosureImportance.Important);
        var kapLines = new List<string> { $"Son 24 saatte {important} önemli bildirim; takip listende {mine.Count}." };
        kapLines.AddRange(mine.Take(4).Select(d => $"{string.Join(", ", d.Codes)}: {d.Subject}"));
        sections.Add(new("KAP", kapLines));

        var applications = await ipo.GetAllAsync(cancellationToken);
        if (applications.Count > 0)
        {
            var inReview = applications.Count(a => a.Status == IpoStatus.InReview);
            var approvedWeek = applications.Count(a => a.ApprovedOn >= today.AddDays(-7));
            var newDay = applications.Count(a => a.FirstSeenAt >= now.AddDays(-1));
            sections.Add(new("Halka arz", [$"{inReview} başvuru incelemede; son 7 günde {approvedWeek} onay, son 24 saatte {newDay} yeni başvuru."]));
        }

        var yesterday = await transactions.GetTotalsAsync(today.AddDays(-1), today.AddDays(-1), cancellationToken);
        var month = await transactions.GetTotalsAsync(new DateOnly(today.Year, today.Month, 1), today, cancellationToken);
        sections.Add(new("Hesap defteri",
        [
            $"Dün: {Money(yesterday.Expense)} gider, {Money(yesterday.Income)} gelir.",
            $"Bu ay: {Money(month.Expense)} gider, net {Money(month.Net)}."
        ]));

        var title = $"Sabah Bülteni · {local.ToString("d MMMM yyyy, dddd", Tr)}";
        return (title, sections);
    }

    public static string Render(IReadOnlyList<SummarySection> sections)
        => string.Join("\n\n", sections.Select(s => $"■ {s.Heading}\n" + string.Join("\n", s.Lines.Select(l => $"• {l}"))));

    // Bugünün özeti daha önce gönderilmediyse gönderir (anahtar günü içerir).
    public async Task<bool> SendAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var (title, sections) = await BuildAsync(cancellationToken);
        var isNew = await notifications.AddIfNewAsync(new Notification
        {
            Kind = NotificationKind.MorningSummary, Title = title, Body = Render(sections),
            CreatedAt = time.GetUtcNow(), DedupKey = $"summary:{today:yyyy-MM-dd}"
        }, cancellationToken);
        await dispatcher.SendPendingAsync(cancellationToken);
        return isNew;
    }

    // Açılışta çağrılır: bilgisayar 08:30'dan sonra açıldıysa günün özeti yine gelsin.
    public async Task<bool> SendIfDueAsync(CancellationToken cancellationToken = default)
        => TimeOnly.FromDateTime(time.GetLocalNow().DateTime) >= SendAfter && await SendAsync(cancellationToken);

    private static string Change(decimal percent) => $"{(percent >= 0 ? "▲" : "▼")}%{Math.Abs(percent).ToString("0.00", Tr)}";

    private static string Price(MarketQuote q)
        => q.AssetClass == Domain.Market.MarketAssetClass.Index ? q.Price.ToString("N2", Tr) : AlertEvaluator.Price(q.Price, q.Currency);

    private static string Money(decimal value) => AlertEvaluator.Price(value, "TRY");
}
