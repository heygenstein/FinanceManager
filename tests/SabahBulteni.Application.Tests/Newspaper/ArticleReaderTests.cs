using SabahBulteni.Application.News;
using SabahBulteni.Application.Newspaper;
using SabahBulteni.Application.Tests.News;
using SabahBulteni.Domain.News;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace SabahBulteni.Application.Tests.Newspaper;

public class ArticleReaderTests
{
    private sealed class Pages(FetchedArticle? article) : IArticleFetcher
    {
        public int Calls { get; private set; }
        public Task<FetchedArticle?> FetchAsync(string url, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(article);
        }
        public Task<string?> FetchImageAsync(string url, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }

    private static readonly string LongParagraph = string.Join(" ", Enumerable.Repeat("The chip is faster than the last one.", 20));

    private static NewsArticle Article(string language) => new()
    {
        Source = "BBC", Title = language == "tr" ? "Başlık" : "TR başlık", OriginalTitle = language == "tr" ? null : "Headline",
        Url = "https://bbc.com/a", Language = language, PublishedAt = DateTimeOffset.UnixEpoch,
    };

    private static ArticleReader Reader(NewsArticle? stored, IArticleFetcher pages, ITranslator translator) =>
        new(stored is null ? new NewsTranslationTests.Repository() : new NewsTranslationTests.Repository(stored),
            pages, translator, new MemoryCache(new MemoryCacheOptions()), NullLogger<ArticleReader>.Instance);

    [Fact]
    public async Task Read_TranslatesForeignArticle_AndCachesIt()
    {
        var pages = new Pages(new FetchedArticle(null, "Jane Doe", [new("h", "A new chip"), new("p", LongParagraph)]));
        var translator = new NewsTranslationTests.Translator(texts => texts.Select(t => "TR:" + t).ToList());
        var reader = Reader(Article("en"), pages, translator);

        var view = await reader.ReadAsync("https://bbc.com/a");

        Assert.NotNull(view);
        Assert.True(view.Complete);
        Assert.True(view.Translated);
        Assert.Equal(["TR:A new chip", "TR:" + LongParagraph], view.Blocks.Select(b => b.Text));
        Assert.Equal("h", view.Blocks[0].Kind);

        await reader.ReadAsync("https://bbc.com/a");
        Assert.Equal(1, pages.Calls);   // ikinci okuma bellekten
    }

    [Fact]
    public async Task Read_WhenTranslatorIsDown_ShowsOriginalText()
    {
        var reader = Reader(Article("en"), new Pages(new FetchedArticle(null, null, [new("p", LongParagraph)])),
            new NewsTranslationTests.Translator(_ => null));

        var view = await reader.ReadAsync("https://bbc.com/a");

        Assert.False(view!.Translated);
        Assert.True(view.NeedsTranslation);
        Assert.Equal(LongParagraph, view.Blocks[0].Text);
    }

    [Fact]
    public async Task Read_ShortText_IsMarkedIncomplete()
    {
        // Abonelik duvarı: yalnızca iki satır.
        var reader = Reader(Article("tr"), new Pages(new FetchedArticle(null, null, [new("p", "Subscribe to read.")])),
            new NewsTranslationTests.Translator(_ => throw new InvalidOperationException("çevrilmemeli")));

        var view = await reader.ReadAsync("https://bbc.com/a");

        Assert.False(view!.Complete);
        Assert.Empty(view.Blocks);
    }

    [Fact]
    public async Task ReadStory_FallsBackToTheNextSource_WhenTheFirstIsPaywalled()
    {
        var ft = Article("en");
        ft.Url = "https://ft.com/a";
        var bbc = Article("en");
        bbc.Url = "https://bbc.com/b";
        var pages = new UrlPages(new()
        {
            ["https://ft.com/a"] = new FetchedArticle(null, null, [new("p", "Subscribe to read.")]),
            ["https://bbc.com/b"] = new FetchedArticle(null, null, [new("p", LongParagraph)]),
        });
        var reader = new ArticleReader(new NewsTranslationTests.Repository(ft, bbc), pages,
            new NewsTranslationTests.Translator(texts => texts.ToList()), new MemoryCache(new MemoryCacheOptions()), NullLogger<ArticleReader>.Instance);

        var view = await reader.ReadStoryAsync(["https://ft.com/a", "https://bbc.com/b"]);

        Assert.True(view!.Complete);
        Assert.Equal("https://bbc.com/b", view.Url);
    }

    [Fact]
    public void StoriesToPrepare_FrontPageFirst_WithoutDealsOrRepeats()
    {
        Story S(string url, NewsSection section = NewsSection.Technology) => new(url, null, null, section, DateTimeOffset.UnixEpoch, url, [new("X", url)]);
        var lead = S("lead");
        var edition = new NewspaperEdition(default, 1, default, "", null, [], null, [], null!,
        [
            new NewspaperPage(1, "front", "Manşet", lead, [S("h1"), S("h2")], []),
            new NewspaperPage(2, "technology", "Teknoloji", S("t-lead"), [S("t1"), S("h1"), S("t2"), S("t3"), S("t4")], [S("brief")]),
            new NewspaperPage(8, "deals", "Fırsatlar", S("d-lead", NewsSection.Deals), [], []),
        ]);

        var urls = ArticleReader.StoriesToPrepare(edition).Select(s => s.Url);

        Assert.Equal(["lead", "h1", "h2", "t-lead", "t1", "t2"], urls);
    }

    private sealed class UrlPages(Dictionary<string, FetchedArticle> pages) : IArticleFetcher
    {
        public Task<FetchedArticle?> FetchAsync(string url, CancellationToken cancellationToken = default) => Task.FromResult(pages.GetValueOrDefault(url));
        public Task<string?> FetchImageAsync(string url, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }

    [Fact]
    public async Task Read_UnknownAddress_IsRefused()
    {
        var pages = new Pages(null);
        var reader = Reader(null, pages, new NewsTranslationTests.Translator(_ => null));

        Assert.Null(await reader.ReadAsync("http://127.0.0.1:5432/"));
        Assert.Equal(0, pages.Calls);
    }
}
