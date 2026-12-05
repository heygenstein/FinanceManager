namespace FinanceManager.Domain.Newsletter;

// Gönderilmiş bir bülten sayısı. Her gün için tek kayıt (anahtar: Date): aynı gün iki kez gönderilmesin.
public class NewsletterIssue
{
    public DateOnly Date { get; set; }
    public int IssueNumber { get; set; }
    public string Subject { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public int SentCount { get; set; }
    public int FailedCount { get; set; }
}
