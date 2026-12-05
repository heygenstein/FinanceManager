using System.Text.Json;
using System.Xml.Linq;
using FinanceManager.Domain.News;
using FinanceManager.Infrastructure.News;

namespace FinanceManager.Infrastructure.Tests.News;

public class KapParserTests
{
    // KAP arama yanıtından kısaltılmış örnek: bir şirket bildirimi, bir Borsa İstanbul duyurusu (kodsuz), bir bozuk satır.
    private const string Json = """
        [
          {"publishDate":"01.12.2026 21:53:33","kapTitle":"AYES ÇELİK HASIR VE ÇİT SANAYİ A.Ş.","disclosureClass":"ODA",
           "subject":"Payların Geri Alınmasına İlişkin Bildirim","summary":"01.12.2026 Tarihli Pay Geri Alım İşlemleri",
           "disclosureIndex":1704899,"stockCodes":"AYES"},
          {"publishDate":"01.12.2026 10:00:02","kapTitle":"BORSA İSTANBUL A.Ş.","disclosureClass":"DKB",
           "subject":"Pay Bazında Devre Kesici Bildirimi","summary":null,"disclosureIndex":1704500,"stockCodes":null},
          {"publishDate":"bozuk","kapTitle":"X","subject":"Y","disclosureIndex":1}
        ]
        """;

    private static readonly IReadOnlyList<Disclosure> Parsed = KapParser.Parse(JsonDocument.Parse(Json).RootElement);

    [Fact]
    public void Parse_SkipsRowsWithInvalidDates()
    {
        Assert.Equal(2, Parsed.Count);
    }

    [Fact]
    public void Parse_ConvertsIstanbulTimeAndTitleCasesCompany()
    {
        var d = Parsed[0];
        Assert.Equal(1704899, d.Id);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 21, 53, 33, TimeSpan.FromHours(3)), d.PublishedAt);
        Assert.Equal(TimeSpan.Zero, d.PublishedAt.Offset);   // veritabanına yazılabilmesi için UTC
        Assert.Equal("Ayes Çelik Hasır ve Çit Sanayi A.Ş.", d.Company);
        Assert.Equal("https://www.kap.org.tr/tr/Bildirim/1704899", d.Url);
        Assert.Equal(DisclosureImportance.Normal, d.Importance);
    }

    [Fact]
    public void Parse_HandlesMissingCodesAndSummary()
    {
        var d = Parsed[1];
        Assert.Equal("", d.StockCodes);
        Assert.Null(d.Summary);
        Assert.Equal(DisclosureImportance.Noise, d.Importance);
    }

    [Theory]
    [InlineData("TÜRKİYE GARANTİ BANKASI A.Ş.", "Türkiye Garanti Bankası A.Ş.")]
    [InlineData("İŞ GAYRİMENKUL YATIRIM ORTAKLIĞI A.Ş.", "İş Gayrimenkul Yatırım Ortaklığı A.Ş.")]
    [InlineData("EMLAK KONUT GYO", "Emlak Konut GYO")]
    public void ToTitle_UsesTurkishCasing(string upper, string expected)
    {
        Assert.Equal(expected, TurkishText.ToTitle(upper));
    }
}

public class RssParserTests
{
    private const string Rss = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0"><channel>
          <item>
            <title><![CDATA[ASELSAN&#39;dan Şili'de   iş birliği]]></title>
            <link>https://www.trthaber.com/haber/ekonomi/aselsan-965081.html</link>
            <pubDate>Tue, 01 Dec 2026 20:26:00 +0300</pubDate>
          </item>
          <item>
            <title>Avrupa borsaları yükselişle kapandı</title>
            <link>https://www.dunya.com/finans/haberler/avrupa</link>
            <pubDate>Tue, 01 Dec 2026 19:04:30 GMT</pubDate>
          </item>
          <item><title>Bağlantısız haber</title></item>
          <item><title>Zararlı bağlantı</title><link>javascript:alert(1)</link></item>
        </channel></rss>
        """;

    private static readonly IReadOnlyList<NewsArticle> Parsed = RssParser.Parse(XDocument.Parse(Rss), "Test");

    [Fact]
    public void Parse_KeepsOnlyItemsWithHttpLinks()
    {
        Assert.Equal(2, Parsed.Count);
        Assert.All(Parsed, a => Assert.Equal("Test", a.Source));
    }

    [Fact]
    public void Parse_DecodesEntitiesAndCollapsesSpaces()
    {
        Assert.Equal("ASELSAN'dan Şili'de iş birliği", Parsed[0].Title);
    }

    [Theory]
    [InlineData("Tue, 01 Dec 2026 20:26:00 +0300", 17, 26)]
    [InlineData("Tue, 01 Dec 2026 19:04:30 GMT", 19, 4)]
    [InlineData("Tue, 1 Dec 2026 09:00:00 +0000", 9, 0)]
    public void ParseDate_HandlesRfc822Variants(string text, int utcHour, int minute)
    {
        var date = RssParser.ParseDate(text);
        Assert.NotNull(date);
        Assert.Equal(utcHour, date.Value.UtcDateTime.Hour);
        Assert.Equal(minute, date.Value.UtcDateTime.Minute);
    }

    [Fact]
    public void ParseDate_Garbage_ReturnsNull()
    {
        Assert.Null(RssParser.ParseDate("dün akşam"));
    }
}

public class RssMediaTests
{
    private static XElement Item(string inner) =>
        XElement.Parse($"""<item xmlns:media="http://search.yahoo.com/mrss/">{inner}</item>""");

    [Fact]
    public void Image_ReadsEnclosure()
    {
        Assert.Equal("https://cdn.x.com/a.jpg", RssParser.Image(Item("""<enclosure url="https://cdn.x.com/a.jpg" type="image/jpeg"/>"""), ""));
    }

    [Fact]
    public void Image_ReadsMediaContentAndThumbnail()
    {
        Assert.Equal("https://cdn.x.com/b.jpg", RssParser.Image(Item("""<media:content url="https://cdn.x.com/b.jpg" medium="image"/>"""), ""));
        Assert.Equal("https://cdn.x.com/c.jpg", RssParser.Image(Item("""<media:thumbnail url="https://cdn.x.com/c.jpg"/>"""), ""));
        // Birden çok boyut: en geniş olan
        Assert.Equal("https://cdn.x.com/big.jpg", RssParser.Image(Item(
            """<media:content width="140" url="https://cdn.x.com/small.jpg"/><media:content width="460" url="https://cdn.x.com/big.jpg"/>"""), ""));
    }

    [Fact]
    public void Image_FallsBackToImgInDescription_AndRejectsHttp()
    {
        Assert.Equal("https://cdn.x.com/d.jpg", RssParser.Image(Item(""), """<p><img src="https://cdn.x.com/d.jpg" /> metin</p>"""));
        Assert.Null(RssParser.Image(Item("""<enclosure url="http://cdn.x.com/a.jpg" type="image/jpeg"/>"""), ""));
    }

    [Fact]
    public void Summary_StripsTagsAndShortensAtWordBoundary()
    {
        Assert.Equal("Merkez Bankası faizi sabit tuttu.", RssParser.Summary("<p>Merkez Bankası <b>faizi</b> sabit tuttu.</p>"));
        Assert.Null(RssParser.Summary("<img src='x'/>"));

        var longText = string.Join(' ', Enumerable.Repeat("kelime", 80));
        var summary = RssParser.Summary(longText)!;
        Assert.True(summary.Length <= RssParser.MaxSummaryLength + 1);
        Assert.EndsWith("kelime…", summary);
    }
}
