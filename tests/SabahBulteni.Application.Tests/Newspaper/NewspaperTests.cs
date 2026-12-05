using SabahBulteni.Application.News;
using SabahBulteni.Application.Newspaper;
using SabahBulteni.Domain.News;

namespace SabahBulteni.Application.Tests.Newspaper;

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

    private static NewsArticle A(string source, string title, int hoursAgo = 1, string? image = null, NewsSection section = NewsSection.Technology) => new()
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

    private static NewsArticle B(string source, string title, string summary, NewsSection section = NewsSection.Deals) =>
        A(source, title, section: section) is var a ? WithSummary(a, summary) : a;

    private static NewsArticle WithSummary(NewsArticle a, string summary) { a.Summary = summary; return a; }

    // Gazeteyi dolduran, birbirinden farklı haberler: kelime sıklığı gerçekçi olsun.
    private static IEnumerable<NewsArticle> Filler(NewsSection section) =>
    [
        B("AA", "Süper Lig'de 14. hafta yarın başlıyor", "Trendyol Süper Lig'de 14. hafta maçları yarın oynanacak.", section),
        B("TRT Haber", "Milli takım kampa giriyor", "A Milli Takım hazırlık maçları için kampa girecek.", section),
        B("Sabah", "Ünlü şarkıcı yeni albümünü duyurdu", "Sevilen şarkıcı yeni albümünün çıkış tarihini paylaştı.", section),
    ];

    [Fact]
    public void Cluster_MergesSameStoryWithDifferentHeadlinesBySummary()
    {
        var stories = StoryClusterer.Cluster(Filler(NewsSection.Deals).Concat(
        [
            B("Habertürk", "\"Yaptırdığım herhangi bir işlem yok\"",
                "Oyuncu Fahriye Evcen, Demet Akalın'ın yorumuna yanıt verdi. Estetik iddialarını reddeden oyuncu, \"Yaptırdığım herhangi bir işlem yok\" dedi."),
            B("CNN Türk", "Burak Özçivit'in eşi Fahriye Evcen'den 'estetik' iddialarına yanıt",
                "Fahriye Evcen, estetik iddialarına dair ilk kez açıklamada bulundu. 'Yaptırdığım herhangi bir işlem yok' diyen yıldız, nelere dikkat ettiğini sıraladı."),
        ]), Now);

        var evcen = Assert.Single(stories, s => s.Sources.Any(x => x.Source == "CNN Türk"));
        Assert.Equal(["CNN Türk", "Habertürk"], evcen.Sources.Select(x => x.Source).Order());
    }

    [Fact]
    public void Cluster_DoesNotMergeBySummary_WhenSameSourceTemplate()
    {
        // Aynı kaynağın her maç haberine koyduğu kalıp cümle: farklı maçlar birleşmemeli.
        var stories = StoryClusterer.Cluster(Filler(NewsSection.Sports).Concat(
        [
            B("Sabah", "Fenerbahçe, Başakşehir deplasmanında", "Maçın heyecanı canlı sohbet odasında yaşanıyor, misli ile takip et.", NewsSection.Sports),
            B("Sabah", "Chelsea'nin konuğu Liverpool", "Maçın heyecanı canlı sohbet odasında yaşanıyor, misli ile takip et.", NewsSection.Sports),
        ]), Now);

        Assert.Equal(5, stories.Count);
    }

    [Fact]
    public void Cluster_DoesNotMergeBySummary_WhenOnlyCommonWordsShared()
    {
        var stories = StoryClusterer.Cluster(Filler(NewsSection.Sports).Concat(
        [
            B("AA", "Trabzonspor, Arca Çorum FK'yi konuk edecek", "Trendyol Süper Lig'in 14. haftasında Trabzonspor yarın sahasında karşılaşacak.", NewsSection.Sports),
            B("Sabah", "Beşiktaş, Samsunspor'u ağırlayacak", "Trendyol Süper Lig'in 14. haftasında Beşiktaş yarın sahasında karşılaşacak.", NewsSection.Sports),
        ]), Now);

        Assert.Equal(5, stories.Count);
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
        var pages = NewspaperService.Layout(Many("g", NewsSection.Technology, 40), Many("e", NewsSection.Economy, 20),
            Many("s", NewsSection.Sports, 40), Many("m", NewsSection.Deals, 20));

        Assert.Equal(["front", "technology", "technology", "economy", "economy", "sports", "sports", "deals"], pages.Select(p => p.Section));
        Assert.Equal(Enumerable.Range(1, 8), pages.Select(p => p.Number));
    }

    [Fact]
    public void Layout_FrontLeadIsMostCoveredStory_AndPagesDoNotRepeatStories()
    {
        var technology = Many("g", NewsSection.Technology, 40);
        technology.Insert(5, S("büyük haber", NewsSection.Technology, sources: 5));
        var pages = NewspaperService.Layout(technology, [], Many("s", NewsSection.Sports, 40), []);

        Assert.Equal("büyük haber", pages[0].Lead!.Title);
        Assert.DoesNotContain(pages[0].Stories, s => s.Title == "büyük haber");

        // Manşet 2. sayfada tekrar etmez.
        Assert.NotEqual("büyük haber", pages[1].Lead!.Title);

        var technologyTitles = pages.Where(p => p.Section == "technology")
            .SelectMany(p => new[] { p.Lead }.Concat(p.Stories).Concat(p.Briefs)).OfType<Story>().Select(s => s.Title).ToList();
        Assert.Equal(technologyTitles.Count, technologyTitles.Distinct().Count());
    }

    [Fact]
    public void Layout_EmptySectionsStillProducePages()
    {
        var pages = NewspaperService.Layout([], [], [], []);
        Assert.Equal(8, pages.Count);
        Assert.All(pages, p => Assert.Null(p.Lead));
    }
}
