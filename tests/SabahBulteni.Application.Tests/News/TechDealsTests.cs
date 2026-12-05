using SabahBulteni.Application.News;
using SabahBulteni.Domain.News;
using Microsoft.Extensions.Logging.Abstractions;

namespace SabahBulteni.Application.Tests.News;

public class TechDealsTests
{
    [Theory]
    [InlineData("Samsung Galaxy S26 Ultra 512 GB (54.999 TRY)")]
    [InlineData("Logitech MX Master 4 kablosuz mouse")]
    [InlineData("Kingston 1 TB NVMe SSD (2.149 TRY)")]
    [InlineData("Xiaomi Redmi Buds kulaklıklar yarı fiyatına")]
    [InlineData("LG 27 inç 4K monitör")]
    [InlineData("Sony PS5 Slim Digital")]
    public void IsTechProduct_AcceptsGadgets(string title) => Assert.True(TechDeals.IsTechProduct(title));

    [Theory]
    [InlineData("6 Paket Türk Kahvesi (54 TRY)")]
    [InlineData("Ariel 7 kg (349 TRY)")]
    [InlineData("Altınyıldız Classics Mont (949 TRY)")]
    [InlineData("Program yapımcısı maç sonrası açıklama yaptı")]   // "ram" ve "mac" kelime içinde
    [InlineData("Nehir Fiesta 60 Parça Çatal Kaşık Takımı")]
    public void IsTechProduct_RejectsEverythingElse(string title) => Assert.False(TechDeals.IsTechProduct(title));

    [Theory]
    [InlineData("iPhone 17 Pro fiyatı düştü, işte yeni fiyat", true)]
    [InlineData("Amazon'da Kindle indirime girdi", true)]
    [InlineData("Galaxy S26+ 256 GB, 68.499 TL’ye indi", true)]
    [InlineData("MacBook Air fiyatı 39.999 TL'ye düştü", true)]
    [InlineData("Apple yeni iPhone'u tanıttı", false)]
    public void IsDealHeadline(string title, bool expected) => Assert.Equal(expected, TechDeals.IsDealHeadline(title));
}

public class NewsPreparationTests
{
    private static NewsArticle A(string title, string? summary = null) =>
        new() { Source = "X", Title = title, Summary = summary, Url = $"https://x.com/{title.GetHashCode()}", PublishedAt = DateTimeOffset.UnixEpoch };

    [Fact]
    public void Prepare_MarksForeignNewsForTranslation()
    {
        var feed = new NewsFeed("The Verge", "https://v.com/rss", NewsSection.Technology, Language: "en");
        var article = Assert.Single(NewsService.Prepare(feed, [A("Apple unveils the M6 MacBook Pro")]));

        Assert.Equal(NewsSection.Technology, article.Section);
        Assert.Equal("en", article.Language);
        Assert.True(article.NeedsTranslation);
    }

    [Fact]
    public void Prepare_DealCommunity_KeepsOnlyTechProducts()
    {
        var feed = new NewsFeed("Sıcak Fırsatlar", "https://s.com/feed.xml", NewsSection.Deals, Filter: FeedFilter.TechProducts);
        var kept = NewsService.Prepare(feed, [A("6 Paket Türk Kahvesi (54 TRY)"), A("Kingston 1 TB NVMe SSD (2.149 TRY)")]);

        Assert.Equal("Kingston 1 TB NVMe SSD (2.149 TRY)", Assert.Single(kept).Title);
        Assert.False(kept[0].NeedsTranslation);
    }

    [Fact]
    public void Prepare_TechSite_KeepsOnlyGadgetDealHeadlines()
    {
        var feed = new NewsFeed("Webtekno", "https://w.com/rss.xml", NewsSection.Deals, Filter: FeedFilter.DealHeadlines);
        var kept = NewsService.Prepare(feed,
        [
            A("Apple yeni iPhone 18'i tanıttı"),
            A("Amazon'da Kindle Paperwhite indirime girdi"),
            A("Market zincirinde deterjan indirimi başladı"),
        ]);

        Assert.Equal("Amazon'da Kindle Paperwhite indirime girdi", Assert.Single(kept).Title);
    }
}

public class NewsTranslationTests
{
    internal sealed class Repository(params NewsArticle[] pending) : INewsRepository
    {
        public List<NewsArticle> Saved { get; } = [];
        public Task<IReadOnlyList<NewsArticle>> GetPendingTranslationAsync(int limit, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<NewsArticle>>(pending.Where(a => a.NeedsTranslation).Take(limit).ToList());
        public Task SaveTranslationsAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken = default)
        {
            Saved.AddRange(articles);
            return Task.CompletedTask;
        }
        public Task<int> AddNewAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<IReadOnlyList<NewsArticle>> GetLatestAsync(int limit, NewsSection? section = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NewsArticle>>([]);
        public Task<IReadOnlyList<NewsArticle>> GetSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NewsArticle>>([]);
        public Task<int> DeleteOlderThanAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<NewsArticle?> GetByUrlAsync(string url, CancellationToken cancellationToken = default) => Task.FromResult(pending.FirstOrDefault(a => a.Url == url));
    }

    internal sealed class Translator(Func<IReadOnlyList<string>, IReadOnlyList<string>?> translate) : ITranslator
    {
        public List<IReadOnlyList<string>> Requests { get; } = [];
        public Task<IReadOnlyList<string>?> TranslateAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Requests.Add(texts);
            return Task.FromResult(translate(texts));
        }
    }

    private sealed class NoPages : IArticleFetcher
    {
        public Task<FetchedArticle?> FetchAsync(string url, CancellationToken cancellationToken = default) => Task.FromResult<FetchedArticle?>(null);
        public Task<string?> FetchImageAsync(string url, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }

    private sealed class NoFeeds : INewsFeedSource
    {
        public Task<IReadOnlyList<NewsArticle>> GetAsync(NewsFeed feed, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NewsArticle>>([]);
    }

    private static NewsArticle Pending(string title, string? summary) =>
        new() { Title = title, Summary = summary, Language = "en", NeedsTranslation = true, Url = "https://x.com/" + title };

    private static NewsService Service(INewsRepository repository, ITranslator translator) =>
        new(new NoFeeds(), repository, translator, new NoPages(), TimeProvider.System, NullLogger<NewsService>.Instance);

    [Fact]
    public async Task TranslatePending_TranslatesTitleAndSummary_KeepsOriginalTitle()
    {
        var repository = new Repository(Pending("Apple unveils M6", "The new chip is fast."), Pending("Fed holds rates", null));
        var translator = new Translator(texts => texts.Select(t => "TR:" + t).ToList());

        Assert.Equal(2, await Service(repository, translator).TranslatePendingAsync());

        // Başlık ve özet tek istekte gider (sunucu özetten özel adları öğrenir).
        Assert.Equal(["Apple unveils M6", "The new chip is fast.", "Fed holds rates"], Assert.Single(translator.Requests));
        var apple = repository.Saved[0];
        Assert.Equal(("TR:Apple unveils M6", "TR:The new chip is fast.", "Apple unveils M6", false),
            (apple.Title, apple.Summary, apple.OriginalTitle, apple.NeedsTranslation));
        Assert.Equal("TR:Fed holds rates", repository.Saved[1].Title);
    }

    [Fact]
    public async Task TranslatePending_WhenServerIsDown_LeavesNewsWaiting()
    {
        var article = Pending("Apple unveils M6", null);
        var repository = new Repository(article);

        Assert.Equal(0, await Service(repository, new Translator(_ => null)).TranslatePendingAsync());

        Assert.Empty(repository.Saved);
        Assert.True(article.NeedsTranslation);
        Assert.Equal("Apple unveils M6", article.Title);
    }
}

public class GuideFilterTests
{
    [Theory]
    [InlineData("How to access the redesigned ChatGPT app")]
    [InlineData("Thermal pads vs. thermal paste: what's the difference?")]
    [InlineData("The best mechanical keyboards for 2026")]
    [InlineData("Hungryroot Coupon Codes: 30% Off This December 2026")]
    [InlineData("What is a USB 'power surge' and how does it affect your PC?")]
    [InlineData("Quantum error correction, explained")]
    public void IsJunk_DropsGuidesAndShopping(string title) => Assert.True(HeadlineQuality.IsJunk(title));

    [Theory]
    [InlineData("Samsung Galaxy S25 faces US import ban over a single camera feature")]
    [InlineData("Trump defends Jensen Huang day after Nvidia CEO's grilling in Congress")]
    [InlineData("What Nvidia's new chip means for AI startups")]
    public void IsJunk_KeepsNews(string title) => Assert.False(HeadlineQuality.IsJunk(title));
}

public class ImageQualityTests
{
    [Theory]
    [InlineData("https://ichef.bbci.co.uk/ace/standard/240/cpsprodpb/6acd/live/x.jpg", "https://ichef.bbci.co.uk/ace/standard/976/cpsprodpb/6acd/live/x.jpg")]
    [InlineData("https://image.hurimg.com/i/hurriyet/90/620x350/6b13.jpg", "https://image.hurimg.com/i/hurriyet/90/1200x675/6b13.jpg")]
    [InlineData("https://cdn.arstechnica.net/wp-content/uploads/2026/12/a-1152x648.jpg", "https://cdn.arstechnica.net/wp-content/uploads/2026/12/a-1152x648.jpg")]
    public void Upgrade_UsesTheLargeVersion(string url, string expected) => Assert.Equal(expected, ImageQuality.Upgrade(url));
}
