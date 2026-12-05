using FinanceManager.Application.Common;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.Newsletter;
using FinanceManager.Domain.Market;
using FinanceManager.Domain.News;
using FinanceManager.Domain.Newsletter;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Application.Tests.Newsletter;

public class HeadlineWriterTests
{
    private static MarketQuote Q(string symbol, string name, decimal price, decimal changePercent) =>
        new(symbol, name, MarketAssetClass.Index, price, price / (1 + changePercent / 100), "TRY", DateTimeOffset.UtcNow, "Yahoo", true, []);

    [Fact]
    public void Headline_StrongRallyWithBiggestMover()
    {
        var headline = HeadlineWriter.Headline([Q("XU100.IS", "BIST 100", 11140, 1.79m), Q("BZ=F", "Brent Petrol", 91.9m, 4.5m), Q("USDTRY=X", "Dolar", 50.8m, 0.04m)]);
        Assert.Equal("Borsa güçlü yükselişte: BIST 100 %1,8 yukarıda; Brent petrol %4,5 değer kazandı", headline);
    }

    [Fact]
    public void Headline_FlatDayWithoutBigMovers()
    {
        Assert.Equal("Borsa yatay seyrediyor", HeadlineWriter.Headline([Q("XU100.IS", "BIST 100", 11000, 0.1m), Q("USDTRY=X", "Dolar", 50.8m, 0.04m)]));
    }

    [Fact]
    public void Headline_NoData()
    {
        Assert.Equal("Piyasa verileri bekleniyor", HeadlineWriter.Headline([]));
    }

    [Theory]
    [InlineData(true, "BIST 100 seansta %2,3 düşüşle")]
    [InlineData(false, "BIST 100 son seansı %2,3 düşüşle")]
    public void Paragraph_DependsOnSession(bool open, string expectedStart)
    {
        var paragraph = HeadlineWriter.Paragraph([Q("XU100.IS", "BIST 100", 10888.2m, -2.27m)], open);
        Assert.StartsWith(expectedStart, paragraph);
    }

    [Theory]
    [InlineData(2026, 12, 3, 9, 59, false)]   // Perşembe, açılıştan önce
    [InlineData(2026, 12, 3, 10, 0, true)]
    [InlineData(2026, 12, 3, 18, 10, false)]
    [InlineData(2026, 12, 5, 12, 0, false)]   // Cumartesi
    public void IsBistOpen_FollowsSessionHours(int y, int m, int d, int hour, int minute, bool expected)
    {
        Assert.Equal(expected, HeadlineWriter.IsBistOpen(new DateTimeOffset(y, m, d, hour, minute, 0, TimeSpan.FromHours(3))));
    }
}

public class BulletinRendererTests
{
    private static BulletinEdition Edition(string headline = "Borsa yükselişte", IReadOnlyList<NewsView>? news = null) => new(
        new DateOnly(2026, 12, 5), 339, new DateTimeOffset(2026, 12, 5, 5, 30, 0, TimeSpan.Zero),
        headline, "Paragraf.", [], null,
        [new DisclosureView(1704899, DateTimeOffset.UtcNow, "Ayes Çelik A.Ş.", ["AYES"], "Özel Durum Açıklaması (Genel)", null, DisclosureImportance.Important, "https://www.kap.org.tr/tr/Bildirim/1704899", false)],
        new IpoSnapshot(119, [], []),
        news ?? []);

    [Fact]
    public void Html_EscapesTextAndAlwaysHasDisclaimer()
    {
        var html = BulletinRenderer.Html(Edition("<script>alert(1)</script> & yükseliş"));

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("yatırım tavsiyesi değildir", html);
        Assert.Contains("https://www.kap.org.tr/tr/Bildirim/1704899", html);
        Assert.Contains("119 başvuru SPK incelemesinde", html);
    }

    [Fact]
    public void Html_SkipsNewsWithoutHttpsLinks()
    {
        var html = BulletinRenderer.Html(Edition(news:
        [
            new NewsView(1, "AA", "Güvenli haber", "https://www.aa.com.tr/x", DateTimeOffset.UtcNow),
            new NewsView(2, "X", "Şüpheli haber", "http://example.com/x", DateTimeOffset.UtcNow),
        ]));

        Assert.Contains("Güvenli haber", html);
        Assert.DoesNotContain("Şüpheli haber", html);
    }

    [Fact]
    public void E_EscapesOnlyDangerousCharactersAndKeepsTurkishLetters()
    {
        Assert.Equal("Güneş &amp; Çağ &lt;b&gt; &quot;ış&quot;", BulletinRenderer.E("Güneş & Çağ <b> \"ış\""));
    }

    [Fact]
    public void Subject_HasDateAndHeadline()
    {
        Assert.Equal("Sabah Bülteni · 5 Aralık Cumartesi: Borsa yükselişte", BulletinRenderer.Subject(Edition()));
    }

    [Fact]
    public void Text_HasSectionsAndDisclaimer()
    {
        var text = BulletinRenderer.Text(Edition());
        Assert.Contains("KAP'TAN ÖNEMLİ BİLDİRİMLER", text);
        Assert.Contains("AYES: Özel Durum Açıklaması (Genel)", text);
        Assert.Contains("yatırım tavsiyesi değildir", text);
    }
}

public class NewsletterServiceTests
{
    private readonly FakeNewsletterRepository _repository = new();
    private readonly FakeEmailSender _email = new();

    private NewsletterService Create()
        => new(_repository, new FakeComposer(), _email, TestClock.At(2026, 12, 4), NullLogger<NewsletterService>.Instance);

    [Theory]
    [InlineData("  Ali@Example.com ", "ali@example.com")]
    [InlineData("ayse.yilmaz@example.com", "ayse.yilmaz@example.com")]
    public void NormalizeEmail_AcceptsAndLowercases(string input, string expected)
    {
        Assert.Equal(expected, NewsletterService.NormalizeEmail(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ali")]
    [InlineData("ali@localhost")]
    [InlineData("Ali <ali@example.com>")]
    [InlineData("ali@example.com, veli@example.com")]
    public void NormalizeEmail_RejectsInvalid(string input)
    {
        Assert.Throws<BusinessRuleException>(() => NewsletterService.NormalizeEmail(input));
    }

    [Fact]
    public async Task AddSubscriberAsync_Duplicate_Throws()
    {
        var service = Create();
        await service.AddSubscriberAsync("ali@example.com", "Ali");

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.AddSubscriberAsync("ALI@example.com", null));
    }

    [Fact]
    public async Task SendDailyAsync_SendsSeparateEmailToEachActiveSubscriberOncePerDay()
    {
        var service = Create();
        await service.AddSubscriberAsync("ali@example.com", null);
        await service.AddSubscriberAsync("veli@example.com", null);
        var pasif = await service.AddSubscriberAsync("pasif@example.com", null);
        await service.SetActiveAsync(pasif, false);

        var first = await service.SendDailyAsync();
        var second = await service.SendDailyAsync();   // aynı gün tekrar

        Assert.Equal(2, first);
        Assert.Equal(0, second);
        Assert.Equal(["ali@example.com", "veli@example.com"], _email.Sent.Select(m => m.To));   // herkese ayrı e-posta
        var issue = Assert.Single(_repository.Issues);
        Assert.Equal(2, issue.SentCount);
    }

    [Fact]
    public async Task SendDailyAsync_NotConfigured_SendsNothingAndRecordsNothing()
    {
        _email.Configured = false;
        var service = Create();
        await service.AddSubscriberAsync("ali@example.com", null);

        Assert.Equal(0, await service.SendDailyAsync());
        Assert.Empty(_repository.Issues);   // ayarlanınca aynı gün yine gönderilebilsin
    }

    [Fact]
    public async Task SendDailyAsync_FailedRecipient_IsCountedAndOthersStillReceive()
    {
        var service = Create();
        await service.AddSubscriberAsync("bozuk@example.com", null);
        await service.AddSubscriberAsync("ali@example.com", null);
        _email.FailFor.Add("bozuk@example.com");

        Assert.Equal(1, await service.SendDailyAsync());
        Assert.Equal(1, _repository.Issues.Single().FailedCount);
    }

    [Theory]
    [InlineData(8, 29, false)]
    [InlineData(8, 30, true)]
    [InlineData(11, 59, true)]
    [InlineData(12, 0, false)]
    public void IsDue_WindowIsFrom0830To1200(int hour, int minute, bool expected)
    {
        Assert.Equal(expected, NewsletterService.IsDue(new TimeOnly(hour, minute)));
    }

    // --- sahteler ---

    private sealed class FakeComposer : IBulletinComposer
    {
        public Task<BulletinEdition> ComposeAsync(CancellationToken cancellationToken = default) => Task.FromResult(new BulletinEdition(
            new DateOnly(2026, 12, 4), 338, DateTimeOffset.UtcNow, "Manşet", null, [], null, [], new IpoSnapshot(0, [], []), []));
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public bool Configured { get; set; } = true;
        public HashSet<string> FailFor { get; } = [];
        public List<EmailMessage> Sent { get; } = [];
        public bool IsConfigured => Configured;
        public string? FromAddress => Configured ? "ben@example.com" : null;

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            if (FailFor.Contains(message.To)) throw new InvalidOperationException("SMTP reddetti");
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNewsletterRepository : INewsletterRepository
    {
        private readonly List<Subscriber> _subscribers = [];
        public List<NewsletterIssue> Issues { get; } = [];

        public Task<IReadOnlyList<Subscriber>> GetSubscribersAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Subscriber>>(_subscribers.ToList());

        public Task<Subscriber?> FindSubscriberAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(_subscribers.FirstOrDefault(s => s.Email == email));

        public Task<Subscriber> AddSubscriberAsync(Subscriber subscriber, CancellationToken cancellationToken = default)
        {
            subscriber.Id = _subscribers.Count + 1;
            _subscribers.Add(subscriber);
            return Task.FromResult(subscriber);
        }

        public Task UpdateSubscriberAsync(Subscriber subscriber, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<bool> DeleteSubscriberAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(_subscribers.RemoveAll(s => s.Id == id) > 0);

        public Task<NewsletterIssue?> GetIssueAsync(DateOnly date, CancellationToken cancellationToken = default)
            => Task.FromResult(Issues.FirstOrDefault(i => i.Date == date));

        public Task<bool> TryStartIssueAsync(NewsletterIssue issue, CancellationToken cancellationToken = default)
        {
            if (Issues.Any(i => i.Date == issue.Date)) return Task.FromResult(false);
            Issues.Add(issue);
            return Task.FromResult(true);
        }

        public Task FinishIssueAsync(DateOnly date, int sent, int failed, DateTimeOffset finishedAt, CancellationToken cancellationToken = default)
        {
            var issue = Issues.Single(i => i.Date == date);
            issue.SentCount = sent; issue.FailedCount = failed; issue.FinishedAt = finishedAt;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NewsletterIssue>> GetRecentIssuesAsync(int count, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<NewsletterIssue>>(Issues.Take(count).ToList());
    }
}

public class BulletinSectionTests
{
    private static FinanceManager.Application.Newspaper.Story Story(string title, string? image, string url = "https://aa.com.tr/x") =>
        new(title, "Kısa özet", image, FinanceManager.Domain.News.NewsSection.Agenda, DateTimeOffset.UnixEpoch, url,
            [new FinanceManager.Application.Newspaper.StorySource("AA", url)]);

    private static BulletinEdition Edition(params BulletinSection[] sections) => new(
        new DateOnly(2026, 12, 5), 339, DateTimeOffset.UnixEpoch, "Borsa yükselişte", null, [], null, [],
        new IpoSnapshot(0, [], []), [], sections);

    [Fact]
    public void Html_RendersSectionsInNewspaperOrderWithPhotos()
    {
        var html = BulletinRenderer.Html(Edition(
            new BulletinSection("Teknoloji", [Story("Apple yeni çipini tanıttı", "https://img.x/tekno.jpg"), Story("İkinci haber", null)]),
            new BulletinSection("Ekonomi", [Story("Fed faizi sabit tuttu", null)]),
            new BulletinSection("Spor", [Story("Derbide kazanan yok", "https://img.x/spor.jpg")])));

        Assert.Contains("https://img.x/tekno.jpg", html);
        int At(string text) => html.IndexOf(text, StringComparison.Ordinal);
        // Teknoloji → Ekonomi (piyasa kutularıyla) → Spor
        Assert.True(At("Apple yeni çipini") < At("önemli bildirimler"));
        Assert.True(At("önemli bildirimler") < At("Fed faizi sabit"));
        Assert.True(At("Fed faizi sabit") < At("Derbide"));
        Assert.DoesNotContain("Haber bandı", html);
    }

    [Fact]
    public void Html_SkipsInsecurePhotosAndLinks()
    {
        var html = BulletinRenderer.Html(Edition(new BulletinSection("Gündem",
            [Story("Güvenli haber", "http://img.x/a.jpg"), Story("Güvensiz bağlantı", null, "javascript:alert(1)")])));

        Assert.DoesNotContain("http://img.x/a.jpg", html);
        Assert.DoesNotContain("javascript:", html);
    }

    [Fact]
    public void Subject_UsesFirstSectionLead()
    {
        var subject = BulletinRenderer.Subject(Edition(new BulletinSection("Gündem", [Story("Meclis yeni yasayı kabul etti", null)])));
        Assert.Equal("Sabah Bülteni · 5 Aralık Cumartesi: Meclis yeni yasayı kabul etti", subject);
    }
}
