namespace FinanceManager.Domain.Alerts;

// Uygulamanın bildirim kutusundaki bir kayıt. Telegram ayarlıysa oraya da gönderilir.
public class Notification
{
    public long Id { get; set; }
    public int? AlertRuleId { get; set; }
    public NotificationKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? Url { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset? SentToTelegramAt { get; set; }

    // Aynı olayın iki kez bildirilmesini önleyen benzersiz anahtar: "kap:1704899", "rule:3:2026-12-03"...
    public string DedupKey { get; set; } = string.Empty;
}

public enum NotificationKind
{
    Alert = 0,
    MorningSummary = 1,
    System = 2
}
