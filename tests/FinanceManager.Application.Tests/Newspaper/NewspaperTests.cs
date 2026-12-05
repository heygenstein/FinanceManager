using FinanceManager.Application.News;
using FinanceManager.Application.Newspaper;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Tests.Newspaper;

public class HeadlineQualityTests
{
    [Theory]
    [InlineData("AMED - ALANYASPOR MAÇI CANLI İZLE! şifresiz")]
    [InlineData("Cumartesi hangi diziler var? TV yayın akışı")]
    [InlineData("İTO Firma Sorgulama İşlemi Nasıl Yapılır?")]
    [InlineData("Kısa")]
    public void IsJunk_RejectsSeoAndBroadcastTitles(string title) => Assert.True(HeadlineQuality.IsJunk(title));

    [Fact]
    public void IsJunk_KeepsRealNews() => Assert.False(HeadlineQuality.IsJunk("Merkez Bankası politika faizini sabit tuttu"));

    [Theory]
    [InlineData("SON DAKİKA | Derbide kazanan yok", "Derbide kazanan yok")]
    [InlineData("Son dakika: Deprem oldu, hasar yok", "Deprem oldu, hasar yok")]
    [InlineData("GALATASARAY AEK MAÇINA HAZIRLANIYOR", "Galatasaray aek maçına hazırlanıyor")]
    [InlineData("ASELSAN'dan yeni anlaşma", "ASELSAN'dan yeni anlaşma")]
    public void Clean_RemovesBreakingPrefixAndShouting(string raw, string expected) => Assert.Equal(expected, HeadlineQuality.Clean(raw));
}

public class StoryClustererTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 6, 0, 0, TimeSpan.Zero);

    private static NewsArticle A(string source, string title, int hoursAgo = 1, string? image = null, NewsSection section = NewsSection.Agenda) => new()
    {
        Source = source, Title = title, Section = section, ImageUrl = image,
        Url = $"https://{source.Replace(" ", "")}.com/{title.GetHashCode()}", PublishedAt = Now.AddHours(-hoursAgo),
    };

    [Fact]
    public void Cluster_MergesSameStoryFromDifferentSources()
    {
        var stories = StoryClusterer.Cluster(
        [
            A("AA", "Galatasaray AEK maçı hazırlıklarına başladı"),
            A("Sabah", "Galatasaray, AEK maçı hazırlıklarına başladı", image: "https://img/x.jpg"),
            A("Habertürk", "Galatasaray'ın AEK hazırlıkları başladı"),
            A("TRT Haber", "Kartal'da toprak kayması: bina boşaltıldı"),
        ], Now);

        Assert.Equal(2, stories.Count);
        Assert.Equal(3, stories[0].SourceCount);                 // en çok kaynak = en önemli
        Assert.Equal("https://img/x.jpg", stories[0].ImageUrl);  // fotoğraflı olan öne çıkar
    }

    [Fact]
    public void Cluster_RanksByCoverageThenFreshness()
    {
        var stories = StoryClusterer.Cluster(
        [
            A("AA", "Yeni haber tek kaynak", hoursAgo: 1),
            A("AA", "Eski ama çok konuşulan deprem haberi", hoursAgo: 10),
            A("Sabah", "Eski ama çok konuşulan deprem haberi", hoursAgo: 9),
            A("Hürriyet", "Eski ama çok konuşulan deprem haberi", hoursAgo: 8),
        ], Now);

        Assert.Contains("deprem", stories[0].Title);
    }

    [Fact]
    public void Similarity_IgnoresSuffixesAndStopWords()
    {
        var a = StoryClusterer.Tokens("Galatasaray'ın AEK maçı için hazırlıklar");
        var b = StoryClusterer.Tokens("Galatasaray AEK maçına hazırlanıyor");
        Assert.True(StoryClusterer.Similarity(a, b) >= 0.5);
    }
}

public class NewspaperLayoutTests
{
    private static Story S(string title, NewsSection section, int sources = 1) =>
        new(title, null, null, section, DateTimeOffset.UnixEpoch, "https://x.com/" + title,
            Enumerable.Range(0, sources).Select(i => new StorySource($"K{i}", "https://x.com")).ToList());

    private static List<Story> Many(string prefix, NewsSection section, int count) =>
        Enumerable.Range(1, count).Select(i => S($"{prefix}{i}", section)).ToList();

    [Fact]
    public void Layout_HasEightPagesInNewspaperOrder()
    {
        var pages = NewspaperService.Layout(Many("g", NewsSection.Agenda, 40), Many("e", NewsSection.Economy, 20),
            Many("s", NewsSection.Sports, 40), Many("m", NewsSection.Magazine, 20));

        Assert.Equal(["front", "agenda", "agenda", "economy", "economy", "magazine", "sports", "sports"], pages.Select(p => p.Section));
        Assert.Equal(Enumerable.Range(1, 8), pages.Select(p => p.Number));
    }

    [Fact]
    public void Layout_FrontLeadIsMostCoveredStory_AndPagesDoNotRepeatStories()
    {
        var agenda = Many("g", NewsSection.Agenda, 40);
        agenda.Insert(5, S("büyük haber", NewsSection.Agenda, sources: 5));
        var pages = NewspaperService.Layout(agenda, [], Many("s", NewsSection.Sports, 40), []);

        Assert.Equal("büyük haber", pages[0].Lead!.Title);
        Assert.DoesNotContain(pages[0].Stories, s => s.Title == "büyük haber");

        var agendaTitles = pages.Where(p => p.Section == "agenda")
            .SelectMany(p => new[] { p.Lead }.Concat(p.Stories).Concat(p.Briefs)).OfType<Story>().Select(s => s.Title).ToList();
        Assert.Equal(agendaTitles.Count, agendaTitles.Distinct().Count());
    }

    [Fact]
    public void Layout_EmptySectionsStillProducePages()
    {
        var pages = NewspaperService.Layout([], [], [], []);
        Assert.Equal(8, pages.Count);
        Assert.All(pages, p => Assert.Null(p.Lead));
    }
}
