using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Newsletter;

public interface IBulletinComposer
{
    Task<BulletinEdition> ComposeAsync(CancellationToken cancellationToken = default);
}

// Günün baskısı için verileri toplar. Yalnızca herkese açık veriler: piyasa, TCMB, KAP, SPK, haber başlıkları.
public class BulletinComposer(
    IMarketDataProvider market,
    TcmbRatesService tcmb,
    IDisclosureRepository disclosures,
    IIpoRepository ipo,
    NewsService news,
    TimeProvider time) : IBulletinComposer
{
    public async Task<BulletinEdition> ComposeAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var local = time.GetLocalNow();
        var today = DateOnly.FromDateTime(local.DateTime);
        var istanbul = now.ToOffset(TimeSpan.FromHours(3));

        var quotes = await market.GetOverviewQuotesAsync(cancellationToken);

        // Son 24 saatin önemli KAP bildirimleri (en fazla 8).
        var kap = (await disclosures.GetSinceAsync(now.AddDays(-1), DisclosureImportance.Important, cancellationToken))
            .Take(8)
            .Select(d => new DisclosureView(d.Id, d.PublishedAt, d.Company, d.Codes.ToList(), d.Subject, d.Summary, d.Importance, d.Url, false))
            .ToList();

        var applications = await ipo.GetAllAsync(cancellationToken);
        var snapshot = new IpoSnapshot(
            applications.Count(a => a.Status == IpoStatus.InReview),
            applications.Where(a => a.FirstSeenAt >= now.AddDays(-1) && applications.Any(x => x.FirstSeenAt < now.AddDays(-1)))
                .Select(a => a.Company).ToList(),
            applications.Where(a => a.ApprovedOn >= today.AddDays(-3)).Select(a => $"{a.Company} (bülten {a.ApprovalBulletinNo})").ToList());

        return new BulletinEdition(
            today,
            today.DayOfYear,
            now,
            HeadlineWriter.Headline(quotes),
            HeadlineWriter.Paragraph(quotes, HeadlineWriter.IsBistOpen(istanbul)),
            quotes,
            await tcmb.GetLatestAsync(cancellationToken),
            kap,
            snapshot,
            // Aynı haberin farklı kaynaklardaki kopyaları ayıklanır; 10 farklı başlık kalır.
            HeadlineDeduplicator.Distinct(await news.GetLatestAsync(30, cancellationToken)).Take(10).ToList());
    }
}
