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
    string Section,          // front, technology, economy, sports, deals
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
// 1 Manşet · 2–3 Teknoloji · 4–5 Ekonomi · 6–7 Spor · 8 Fırsatlar.
// Teknoloji ve ekonomi dünya kaynaklarından (Türkçeye çevrilmiş), spor ve fırsatlar Türkiye'den.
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

        // Fırsatlar birkaç gün geçerli kalır ve seyrek paylaşılır: son 3 gün.
        var deals = await news.GetSinceAsync(now.AddDays(-3), cancellationToken);
        articles = articles.Where(a => a.Section != NewsSection.Deals).Concat(deals.Where(a => a.Section == NewsSection.Deals)).ToList();

        // Yalnızca şu an okunan akışlar (listeden çıkarılan kaynakların eski kayıtları girmez) ve
        // bugünkü süzgeçten geçenler (süzgeç sonradan sıkılaştırıldıysa eski rehber yazıları girmez).
        var active = NewsService.Feeds.Select(f => (f.Source, f.Section)).ToHashSet();
        var stories = articles
            .Where(a => active.Contains((a.Source, a.Section)) && !HeadlineQuality.IsJunk(a.OriginalTitle ?? a.Title))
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

        var pages = Layout(Section(NewsSection.Technology), Section(NewsSection.WorldEconomy), Section(NewsSection.Sports), Section(NewsSection.Deals));

        return new NewspaperEdition(
            today, today.DayOfYear, now,
            HeadlineWriter.Headline(quotes),
            HeadlineWriter.Paragraph(quotes, HeadlineWriter.IsBistOpen(now.ToOffset(TimeSpan.FromHours(3)))),
            quotes, await tcmb.GetLatestAsync(cancellationToken), kap, ipoSnapshot, pages);
    }

    // Sayfa düzeni. "static": haber listeleriyle doğrudan test edilir.
    public static IReadOnlyList<NewspaperPage> Layout(
        IReadOnlyList<Story> technology, IReadOnlyList<Story> economy, IReadOnlyList<Story> sports, IReadOnlyList<Story> deals)
    {
        // Ön sayfa manşeti: teknoloji ve dünya ekonomisinden en çok kaynağın verdiği haber; eşitlikte teknoloji, sonra fotoğraflı olan.
        var lead = technology.Select(s => (Story: s, Tech: 1)).Concat(economy.Select(s => (Story: s, Tech: 0)))
            .OrderByDescending(x => x.Story.SourceCount).ThenByDescending(x => x.Tech).ThenByDescending(x => x.Story.ImageUrl is not null)
            .Select(x => x.Story).FirstOrDefault();
        IReadOnlyList<Story> WithoutLead(IReadOnlyList<Story> list) => list.Where(s => s != lead).ToList();

        // Ön sayfa "bölümlerden": her bölümden manşet dışındaki ilk iki haber.
        var highlights = new[] { technology, economy, sports, deals }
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
            new NewspaperPage(1, "front", "Manşet", lead, highlights, [], ShowMarkets: true),
            Page(2, "technology", "Teknoloji", WithoutLead(technology), 0, 6, 6),
            Page(3, "technology", "Teknoloji", WithoutLead(technology), 13, 6, 10),
            Page(4, "economy", "Ekonomi", WithoutLead(economy), 0, 4, 0, markets: true, rates: true),
            Page(5, "economy", "Ekonomi", WithoutLead(economy), 5, 4, 8, kap: true, ipo: true),
            Page(6, "sports", "Spor", sports, 0, 6, 6),
            Page(7, "sports", "Spor", sports, 13, 6, 10),
            Page(8, "deals", "Fırsatlar", deals, 0, 15, 12),
        ];
    }
}
