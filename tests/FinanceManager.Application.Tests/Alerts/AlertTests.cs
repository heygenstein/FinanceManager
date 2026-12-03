using FinanceManager.Application.Alerts;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Alerts;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.Market;
using FinanceManager.Domain.News;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinanceManager.Application.Tests.Alerts;

public class AlertEvaluatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly DateTimeOffset RuleCreated = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    private static MarketQuote Quote(decimal price, decimal previousClose, bool delayed = true) =>
        new("THYAO.IS", "Türk Hava Yollari", MarketAssetClass.Equity, price, previousClose, "TRY", DateTimeOffset.UtcNow, "Yahoo", delayed, []);

    private static AlertRule Rule(AlertType type, decimal? threshold) =>
        new() { Id = 7, Type = type, Symbol = "THYAO.IS", Threshold = threshold, CreatedAt = RuleCreated };

    [Theory]
    [InlineData(AlertType.PriceAbove, 320, 321, true)]
    [InlineData(AlertType.PriceAbove, 320, 320, true)]      // eşitlik tetikler
    [InlineData(AlertType.PriceAbove, 320, 319.9, false)]
    [InlineData(AlertType.PriceBelow, 300, 299, true)]
    [InlineData(AlertType.PriceBelow, 300, 301, false)]
    public void EvaluatePrice_ComparesWithThreshold(AlertType type, double threshold, double price, bool expected)
    {
        var message = AlertEvaluator.EvaluatePrice(Rule(type, (decimal)threshold), Quote((decimal)price, 310), Today);
        Assert.Equal(expected, message is not null);
    }

    [Theory]
    [InlineData(103, true)]    // +%3
    [InlineData(97, true)]     // -%3: yön fark etmez
    [InlineData(101, false)]
    public void EvaluatePrice_DailyMoveUsesAbsoluteChange(double price, bool expected)
    {
        var message = AlertEvaluator.EvaluatePrice(Rule(AlertType.DailyMoveAbove, 2.5m), Quote((decimal)price, 100), Today);
        Assert.Equal(expected, message is not null);
    }

    [Fact]
    public void EvaluatePrice_DedupKeyIsPerRulePerDay()
    {
        var message = AlertEvaluator.EvaluatePrice(Rule(AlertType.PriceAbove, 300), Quote(320, 310), Today)!;

        Assert.Equal("rule:7:2026-12-03", message.DedupKey);
        Assert.Contains("₺320,00", message.Body);
        Assert.Contains("gecikmeli", message.Body);
    }

    [Theory]
    [InlineData(0, "TRY", "₺0,00")]
    [InlineData(1, "TRY", "₺1,00")]
    [InlineData(1234.5, "TRY", "₺1.234,50")]
    [InlineData(0.0234, "USD", "$0,0234")]
    public void Price_UsesTwoDecimalsExceptBelowOne(double value, string currency, string expected)
    {
        Assert.Equal(expected, AlertEvaluator.Price((decimal)value, currency));
    }

    [Fact]
    public void EvaluatePrice_WithoutThreshold_DoesNothing()
    {
        Assert.Null(AlertEvaluator.EvaluatePrice(Rule(AlertType.PriceAbove, null), Quote(320, 310), Today));
    }

    [Fact]
    public void EvaluateDisclosures_OnlyWatchedNonNoiseAfterRuleCreation()
    {
        var rule = Rule(AlertType.WatchlistDisclosure, null);
        Disclosure D(long id, DisclosureImportance importance, DateTimeOffset at) =>
            new() { Id = id, Importance = importance, PublishedAt = at, StockCodes = "THYAO", Subject = "Konu", Company = "THY" };

        var messages = AlertEvaluator.EvaluateDisclosures(rule,
        [
            (D(1, DisclosureImportance.Important, RuleCreated.AddHours(1)), true),    // bildirilir
            (D(2, DisclosureImportance.Noise, RuleCreated.AddHours(1)), true),        // gürültü
            (D(3, DisclosureImportance.Important, RuleCreated.AddHours(-1)), true),   // kuraldan önce
            (D(4, DisclosureImportance.Important, RuleCreated.AddHours(1)), false),   // takipte değil
        ]).ToList();

        var only = Assert.Single(messages);
        Assert.Equal("kap:1", only.DedupKey);
        Assert.Equal("https://www.kap.org.tr/tr/Bildirim/1", only.Url);
    }

    [Fact]
    public void EvaluateIpo_IgnoresEventsBeforeRuleCreation()
    {
        var applications = new List<IpoApplication>
        {
            new() { Id = 1, Company = "Eski", Status = IpoStatus.InReview, FirstSeenAt = RuleCreated.AddDays(-30) },
            new() { Id = 2, Company = "Yeni", Status = IpoStatus.InReview, FirstSeenAt = RuleCreated.AddHours(5) },
            new() { Id = 3, Company = "Onaylı", Status = IpoStatus.Approved, ApprovedOn = new(2026, 12, 3), ApprovalBulletinNo = "2026/88" },
            new() { Id = 4, Company = "Eski onay", Status = IpoStatus.Approved, ApprovedOn = new(2026, 11, 1) },
        };

        var newOnes = AlertEvaluator.EvaluateIpo(Rule(AlertType.IpoApplication, null), applications).ToList();
        var approvals = AlertEvaluator.EvaluateIpo(Rule(AlertType.IpoApproved, null), applications).ToList();

        Assert.Equal(["ipo-new:2"], newOnes.Select(m => m.DedupKey));
        Assert.Equal(["ipo-approved:3"], approvals.Select(m => m.DedupKey));
    }
}

public class NotificationDispatcherTests
{
    private readonly FakeNotificationRepository _repository = new();

    private NotificationDispatcher Create(FakeChannel channel) =>
        new(_repository, [channel], TestClock.At(2026, 12, 3), NullLogger<NotificationDispatcher>.Instance);

    [Fact]
    public void Format_EscapesHtmlAndAddsOnlyHttpsLinks()
    {
        var html = NotificationDispatcher.Format(new Notification { Title = "A & B <test>", Body = "1 < 2", Url = "javascript:alert(1)" });

        Assert.Equal("<b>A &amp; B &lt;test&gt;</b>\n1 &lt; 2", html);
        Assert.Contains("<a href=\"https://www.kap.org.tr/x\">",
            NotificationDispatcher.Format(new Notification { Title = "t", Body = "b", Url = "https://www.kap.org.tr/x" }));
    }

    [Fact]
    public async Task SendPendingAsync_ChannelNotConfigured_SendsNothing()
    {
        _repository.Items.Add(new Notification { Id = 1, CreatedAt = TestClock.At(2026, 12, 3).GetUtcNow() });

        Assert.Equal(0, await Create(new FakeChannel(configured: false)).SendPendingAsync());
        Assert.Null(_repository.Items[0].SentToTelegramAt);
    }

    [Fact]
    public async Task SendPendingAsync_SendsAndMarksRecentOnly()
    {
        var now = TestClock.At(2026, 12, 3).GetUtcNow();
        _repository.Items.Add(new Notification { Id = 1, Title = "Yeni", Body = "b", CreatedAt = now.AddHours(-1) });
        _repository.Items.Add(new Notification { Id = 2, Title = "Eski", Body = "b", CreatedAt = now.AddDays(-2) });
        var channel = new FakeChannel(configured: true);

        var sent = await Create(channel).SendPendingAsync();

        Assert.Equal(1, sent);
        Assert.Single(channel.Sent);
        Assert.NotNull(_repository.Items.Single(n => n.Id == 1).SentToTelegramAt);
        Assert.Null(_repository.Items.Single(n => n.Id == 2).SentToTelegramAt);   // 12 saatten eski: gönderilmez
    }

    [Fact]
    public async Task SendPendingAsync_ChannelError_StopsAndLeavesUnsent()
    {
        _repository.Items.Add(new Notification { Id = 1, Title = "t", Body = "b", CreatedAt = TestClock.At(2026, 12, 3).GetUtcNow() });

        var sent = await Create(new FakeChannel(configured: true, fail: true)).SendPendingAsync();

        Assert.Equal(0, sent);
        Assert.Null(_repository.Items[0].SentToTelegramAt);   // bir sonraki çalışmada yeniden denenir
    }

    [Fact]
    public void Render_FormatsSectionsAsBullets()
    {
        var text = MorningSummaryService.Render([new("Piyasalar", ["BIST 100: 11.140,63 ▲%1,79"]), new("KAP", ["Sakin bir gün."])]);
        Assert.Equal("■ Piyasalar\n• BIST 100: 11.140,63 ▲%1,79\n\n■ KAP\n• Sakin bir gün.", text);
    }

    private sealed class FakeChannel(bool configured, bool fail = false) : INotificationChannel
    {
        public List<string> Sent { get; } = [];
        public string Name => "Fake";
        public bool IsConfigured => configured;

        public Task SendAsync(string html, CancellationToken cancellationToken = default)
        {
            if (fail) throw new HttpRequestException("ağ hatası");
            Sent.Add(html);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNotificationRepository : INotificationRepository
    {
        public List<Notification> Items { get; } = [];

        public Task<bool> AddIfNewAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            if (Items.Any(n => n.DedupKey == notification.DedupKey)) return Task.FromResult(false);
            Items.Add(notification);
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<Notification>> GetLatestAsync(int limit, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Notification>>(Items.Take(limit).ToList());

        public Task<int> CountUnreadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Items.Count(n => n.ReadAt is null));

        public Task MarkAllReadAsync(DateTimeOffset readAt, CancellationToken cancellationToken = default)
        {
            Items.ForEach(n => n.ReadAt ??= readAt);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Notification>> GetUnsentAsync(DateTimeOffset since, int limit, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Notification>>(Items.Where(n => n.SentToTelegramAt is null && n.CreatedAt >= since).Take(limit).ToList());

        public Task MarkSentAsync(long id, DateTimeOffset sentAt, CancellationToken cancellationToken = default)
        {
            Items.Single(n => n.Id == id).SentToTelegramAt = sentAt;
            return Task.CompletedTask;
        }
    }
}
