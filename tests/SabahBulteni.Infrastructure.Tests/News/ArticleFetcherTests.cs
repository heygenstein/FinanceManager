using SabahBulteni.Infrastructure.News;

namespace SabahBulteni.Infrastructure.Tests.News;

public class ArticleFetcherTests
{
    [Fact]
    public void Blocks_KeepsOrderAndKind_AsPlainText()
    {
        var blocks = ArticleFetcher.Blocks("""
            <div>
              <p>First   paragraph with <a href="x">a link</a>.</p>
              <figure><img src="a.jpg"><figcaption>Photo: Agency</figcaption></figure>
              <p>Matthew G Eddy/Shutterstock</p>
              <p>Mat Smith/Engadget</p>
              <h2>What happens next</h2>
              <ul><li><p>One point</p></li></ul>
              <blockquote><p>A quote</p></blockquote>
              <p>Last</p>
            </div>
            """);

        Assert.Equal(
            [("p", "First paragraph with a link."), ("h", "What happens next"), ("li", "One point"), ("quote", "A quote"), ("p", "Last")],
            blocks.Select(b => (b.Kind, b.Text)));
    }

    [Theory]
    [InlineData("By Jane Doe", "Jane Doe")]
    [InlineData("BY", null)]
    [InlineData("Lily Hay Newman", "Lily Hay Newman")]
    [InlineData(null, null)]
    public void Byline_DropsEmptyOrPrefixOnly(string? byline, string? expected) => Assert.Equal(expected, ArticleFetcher.Byline(byline));

    [Theory]
    [InlineData("""<meta property="og:image" content="https://cdn.x.com/a.jpg?w=1200&amp;h=630">""", "https://cdn.x.com/a.jpg?w=1200&h=630")]
    [InlineData("""<meta content='https://cdn.x.com/b.png' name='twitter:image'>""", "https://cdn.x.com/b.png")]
    [InlineData("""<meta property="og:image" content="http://insecure.x.com/c.jpg">""", null)]
    [InlineData("""<meta property="og:title" content="https://x.com/not-an-image">""", null)]
    public void OgImage_ReadsHttpsCoverImage(string head, string? expected) => Assert.Equal(expected, ArticleFetcher.OgImage(head));
}
