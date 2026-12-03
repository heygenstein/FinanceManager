using FinanceManager.Domain.Alerts;

namespace FinanceManager.Application.Alerts;

public interface IAlertRepository
{
    Task<IReadOnlyList<AlertRule>> GetRulesAsync(CancellationToken cancellationToken = default);
    Task<AlertRule?> GetRuleAsync(int id, CancellationToken cancellationToken = default);
    Task<AlertRule> AddRuleAsync(AlertRule rule, CancellationToken cancellationToken = default);
    Task UpdateRuleAsync(AlertRule rule, CancellationToken cancellationToken = default);
    Task<bool> DeleteRuleAsync(int id, CancellationToken cancellationToken = default);
}

public interface INotificationRepository
{
    // DedupKey zaten varsa eklemez ve false döner: aynı olay iki kez bildirilmez.
    Task<bool> AddIfNewAsync(Notification notification, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetLatestAsync(int limit, CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(DateTimeOffset readAt, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetUnsentAsync(DateTimeOffset since, int limit, CancellationToken cancellationToken = default);
    Task MarkSentAsync(long id, DateTimeOffset sentAt, CancellationToken cancellationToken = default);
}

// Bildirimin uygulama dışına gittiği kanal. Bugün Telegram; yarın e-posta eklenebilir.
public interface INotificationChannel
{
    string Name { get; }
    bool IsConfigured { get; }
    Task SendAsync(string html, CancellationToken cancellationToken = default);
}

// Arayüze giden şekiller
public record AlertRuleView(
    int Id, AlertType Type, string? Symbol, string? InstrumentName, decimal? Threshold,
    bool IsActive, DateTimeOffset CreatedAt, DateTimeOffset? LastTriggeredAt, string Description);

public record CreateAlertRule(AlertType Type, string? Symbol, decimal? Threshold);

public record NotificationView(
    long Id, NotificationKind Kind, string Title, string Body, string? Url,
    DateTimeOffset CreatedAt, bool IsRead, bool SentToTelegram);

public record ChannelStatus(string Name, bool IsConfigured);

// Bir alarm tetiklenince üretilen mesaj.
public record AlertMessage(string Title, string Body, string? Url, string DedupKey);
