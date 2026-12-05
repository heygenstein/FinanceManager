using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.Tests.Market;
using FinanceManager.Domain.Market;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Tests.News;

public class DisclosureClassifierTests
{
    [Theory]
    [InlineData("Özel Durum Açıklaması (Genel)", DisclosureImportance.Important)]
    [InlineData("Yeni İş İlişkisi", DisclosureImportance.Important)]
    [InlineData("Kar Payı Dağıtım İşlemlerine İlişkin Bildirim", DisclosureImportance.Important)]
    [InlineData("Haber ve Söylentilere İlişkin Açıklama", DisclosureImportance.Important)]
    [InlineData("Pay Bazında Devre Kesici Bildirimi", DisclosureImportance.Noise)]
    [InlineData("Şirket Genel Bilgi Formu", DisclosureImportance.Noise)]
    [InlineData("Pay Dışında Sermaye Piyasası Aracı İşlemlerine İlişkin Bildirim (Faiz İçeren)", DisclosureImportance.Noise)]
    [InlineData("Payların Geri Alınmasına İlişkin Bildirim", DisclosureImportance.Normal)]
    [InlineData("Kredi Derecelendirmesi", DisclosureImportance.Normal)]
    public void Classify_UsesSubject(string subject, DisclosureImportance expected)
    {
        Assert.Equal(expected, DisclosureClassifier.Classify(subject));
    }
}

public class DisclosureServiceTests
{
    [Fact]
    public void DatesToFetch_RefetchesLastStoredDayThroughToday()
    {
        var dates = DisclosureService.DatesToFetch(new DateOnly(2026, 11, 29), new DateOnly(2026, 12, 1));
        Assert.Equal([new(2026, 11, 29), new(2026, 11, 30), new(2026, 12, 1)], dates);
    }

    [Fact]
    public void DatesToFetch_FirstRun_GoesBackSevenDays()
    {
        var dates = DisclosureService.DatesToFetch(null, new DateOnly(2026, 12, 1));
        Assert.Equal(8, dates.Count);   // 24 Kasım - 1 Aralık
        Assert.Equal(new DateOnly(2026, 11, 24), dates[0]);
    }

    [Fact]
    public async Task GetAsync_ScopesFilterByImportanceAndWatchlist()
    {
        var instruments = new FakeInstrumentRepository();
        var thy = await instruments.AddAsync(new Instrument { Symbol = "THYAO.IS", Name = "THY" });
        await instruments.AddToWatchlistAsync(thy.Id, DateTimeOffset.UtcNow);

        var now = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var repository = new FakeDisclosureRepository(
            new Disclosure { Id = 1, PublishedAt = now, StockCodes = "THYAO", Subject = "Pay Bazında Devre Kesici Bildirimi", Importance = DisclosureImportance.Noise },
            new Disclosure { Id = 2, PublishedAt = now, StockCodes = "ASELS", Subject = "Yeni İş İlişkisi", Importance = DisclosureImportance.Important },
            new Disclosure { Id = 3, PublishedAt = now, StockCodes = "GARAN, TGB", Subject = "Kredi Derecelendirmesi", Importance = DisclosureImportance.Normal });

        var service = new DisclosureService(new FakeDisclosureSource(), repository, instruments, TestClock.At(2026, 12, 1));

        var watchlist = await service.GetAsync(DisclosureScope.Watchlist, 3);
        var important = await service.GetAsync(DisclosureScope.Important, 3);
        var all = await service.GetAsync(DisclosureScope.All, 3);

        Assert.Equal([1L], watchlist.Select(d => d.Id));                         // takipteki şirketin gürültüsü bile görünür
        Assert.Equal([1L, 2L], important.Select(d => d.Id).Order());              // önemli + takipteki
        Assert.Equal(3, all.Count);
        Assert.True(all.Single(d => d.Id == 1).IsWatchlisted);
        Assert.Equal(["GARAN", "TGB"], all.Single(d => d.Id == 3).StockCodes);
    }

    private sealed class FakeDisclosureSource : IDisclosureSource
    {
        public Task<IReadOnlyList<Disclosure>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Disclosure>>([]);
    }

    private sealed class FakeDisclosureRepository(params Disclosure[] items) : IDisclosureRepository
    {
        public Task<DateTimeOffset?> GetLatestPublishedAtAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(items.Length == 0 ? (DateTimeOffset?)null : items.Max(d => d.PublishedAt));

        public Task<int> AddNewAsync(IReadOnlyList<Disclosure> disclosures, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<IReadOnlyList<Disclosure>> GetSinceAsync(DateTimeOffset since, DisclosureImportance minimum, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Disclosure>>(items.Where(d => d.PublishedAt >= since && d.Importance >= minimum).ToList());
    }
}

public class NewsFeedTests
{
    [Theory]
    [InlineData("https://www.dunya.com/finans/haberler/avrupa-borsalari", true)]
    [InlineData("https://www.dunya.com/ekonomi/enflasyon", true)]
    [InlineData("https://www.dunya.com/spor/super-lig", false)]
    [InlineData("https://www.dunya.com/gundem/haber", false)]
    public void Accepts_FiltersBySection(string url, bool expected)
    {
        var feed = new NewsFeed("Dünya", "https://www.dunya.com/rss", NewsSection.Economy, ["/ekonomi/", "/finans/"]);
        Assert.Equal(expected, feed.Accepts(url));
    }

    [Fact]
    public void Accepts_WithoutSections_AcceptsEverything()
    {
        Assert.True(new NewsFeed("AA", "https://www.aa.com.tr/rss").Accepts("https://www.aa.com.tr/tr/spor/x"));
    }
}

public class HeadlineDeduplicatorTests
{
    private static NewsView N(long id, string source, string title) => new(id, source, title, "https://x.com/" + id, DateTimeOffset.UtcNow);

    [Fact]
    public void Distinct_KeepsFirstOfSameStoryFromDifferentSources()
    {
        var result = HeadlineDeduplicator.Distinct(
        [
            N(1, "Dünya", "Avrupa'nın en yoğun 10 havalimanından 3'ü Türkiye'de: İstanbul zirveyi kaptırmadı"),
            N(2, "Bloomberg HT", "Avrupa'nın en yoğun 10 havalimanından 3'ü Türkiye'de"),
            N(3, "TRT Haber", "AVRUPA'NIN EN YOĞUN 10 havalimanından 3'ü Türkiye'de"),
            N(4, "AA", "Ticaret Bakanı Bolat: Türkiye, önemli bir üretim ülkesidir"),
        ]);

        Assert.Equal([1L, 4L], result.Select(n => n.Id));
    }

    [Fact]
    public void Signature_IgnoresCaseAndPunctuation()
    {
        Assert.Equal(HeadlineDeduplicator.Signature("Borsa, güne YÜKSELİŞLE başladı!"), HeadlineDeduplicator.Signature("borsa güne yükselişle başladı"));
    }
}
