using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.Newsletter;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Newspaper;

// Gazetenin bir sayfası. Lead: sayfanın baş haberi; Stories: fotoğraflı haberler; Briefs: kısa kısa.
// Ekonomi sayfalarında piyasa, kur, KAP ve halka arz kutuları da yer alır.
public record NewspaperPage(
    int Number,
    string Section,          // front, agenda, economy, magazine, sports
    string Title,
    Story? Lead,
    IReadOnlyList<Story> Stories,
    IReadOnlyList<Story> Briefs,
    bool ShowMarkets = false,
    bool ShowRates = false,
    bool ShowKap = false,
    bool ShowIpo = false);

public record NewspaperEdition(
    DateOnly Date,
    int IssueNumber,
    DateTimeOffset GeneratedAt,
    string MarketHeadline,
    string? MarketParagraph,
    IReadOnlyList<MarketQuote> Quotes,
    TcmbView? Rates,
    IReadOnlyList<DisclosureView> Kap,
    IpoSnapshot Ipo,
    IReadOnlyList<NewspaperPage> Pages);

public interface INewspaperBuilder
{
    Task<NewspaperEdition> BuildAsync(CancellationToken cancellationToken = default);
}

// Haberleri bölümlere ayırır, kümeler ve 8 sayfalık gazeteye dizer:
// 1 Ön sayfa · 2–3 Gündem · 4–5 Ekonomi · 6 Magazin · 7–8 Spor (arka kapak).
public class NewspaperService(
    INewsRepository news,
    IMarketDataProvider market,
    TcmbRatesService tcmb,
    IDisclosureRepository disclosures,
    IIpoRepository ipo,
    TimeProvider time) : INewspaperBuilder
{
    public async Task<NewspaperEdition> BuildAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);

        // Son 24 saat; az haber varsa (ör. bilgisayar uzun kapalı kaldıysa) 48 saat.
        var articles = await news.GetSinceAsync(now.AddHours(-24), cancellationToken);
        if (articles.Count < 60) articles = await news.GetSinceAsync(now.AddHours(-48), cancellationToken);

        var stories = articles
            .GroupBy(a => a.Section)
            .ToDictionary(g => g.Key, g => StoryClusterer.Cluster(g, now));
        IReadOnlyList<Story> Section(NewsSection s) => stories.GetValueOrDefault(s) ?? [];

        var quotes = await market.GetOverviewQuotesAsync(cancellationToken);
        var kap = (await disclosures.GetSinceAsync(now.AddDays(-1), DisclosureImportance.Important, cancellationToken))
            .Take(8)
            .Select(d => new DisclosureView(d.Id, d.PublishedAt, d.Company, d.Codes.ToList(), d.Subject, d.Summary, d.Importance, d.Url, false))
            .ToList();

        var applications = await ipo.GetAllAsync(cancellationToken);
        var hasHistory = applications.Any(a => a.FirstSeenAt < now.AddDays(-1));   // ilk kurulumda "119 yeni başvuru" demesin
        var ipoSnapshot = new IpoSnapshot(
            applications.Count(a => a.Status == IpoStatus.InReview),
            hasHistory ? applications.Where(a => a.FirstSeenAt >= now.AddDays(-1)).Select(a => a.Company).ToList() : [],
            applications.Where(a => a.ApprovedOn >= today.AddDays(-3)).Select(a => $"{a.Company} (bülten {a.ApprovalBulletinNo})").ToList());

        var pages = Layout(Section(NewsSection.Agenda), Section(NewsSection.Economy), Section(NewsSection.Sports), Section(NewsSection.Magazine));

        return new NewspaperEdition(
            today, today.DayOfYear, now,
            HeadlineWriter.Headline(quotes),
            HeadlineWriter.Paragraph(quotes, HeadlineWriter.IsBistOpen(now.ToOffset(TimeSpan.FromHours(3)))),
            quotes, await tcmb.GetLatestAsync(cancellationToken), kap, ipoSnapshot, pages);
    }

    // Sayfa düzeni. "static": haber listeleriyle doğrudan test edilir.
    public static IReadOnlyList<NewspaperPage> Layout(
        IReadOnlyList<Story> agenda, IReadOnlyList<Story> economy, IReadOnlyList<Story> sports, IReadOnlyList<Story> magazine)
    {
        // Ön sayfa manşeti: gündem ve ekonomiden en güçlü haber (en çok kaynağın verdiği).
        var lead = agenda.Concat(economy).OrderByDescending(s => s.SourceCount).ThenByDescending(s => s.ImageUrl is not null).FirstOrDefault();

        // Ön sayfa "bölümlerden": her bölümden manşet dışındaki ilk iki haber.
        var highlights = new[] { agenda, economy, magazine, sports }
            .SelectMany(list => list.Where(s => s != lead).Take(2))
            .ToList();

        static NewspaperPage Page(int number, string section, string title, IReadOnlyList<Story> list, int skip, int stories, int briefs,
            bool markets = false, bool rates = false, bool kap = false, bool ipo = false)
        {
            var slice = list.Skip(skip).ToList();
            return new NewspaperPage(number, section, title,
                slice.FirstOrDefault(),
                slice.Skip(1).Take(stories).ToList(),
                slice.Skip(1 + stories).Take(briefs).ToList(),
                markets, rates, kap, ipo);
        }

        return
        [
            new NewspaperPage(1, "front", "Ön sayfa", lead, highlights, [], ShowMarkets: true),
            Page(2, "agenda", "Gündem", agenda, 0, 6, 6),
            Page(3, "agenda", "Gündem", agenda, 13, 6, 10),
            Page(4, "economy", "Ekonomi", economy, 0, 4, 0, markets: true, rates: true),
            Page(5, "economy", "Ekonomi", economy, 5, 4, 8, kap: true, ipo: true),
            Page(6, "magazine", "Magazin", magazine, 0, 8, 8),
            Page(7, "sports", "Spor", sports, 0, 6, 6),
            Page(8, "sports", "Spor", sports, 13, 6, 10),
        ];
    }
}
