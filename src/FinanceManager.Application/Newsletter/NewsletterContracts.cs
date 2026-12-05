using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Domain.Newsletter;

namespace FinanceManager.Application.Newsletter;

public record EmailMessage(string To, string Subject, string Html, string Text);

// E-posta gönderici (Infrastructure: MailKit + Gmail SMTP). Ayarlar user-secrets'ta.
public interface IEmailSender
{
    bool IsConfigured { get; }
    string? FromAddress { get; }
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public interface INewsletterRepository
{
    Task<IReadOnlyList<Subscriber>> GetSubscribersAsync(CancellationToken cancellationToken = default);
    Task<Subscriber?> FindSubscriberAsync(string email, CancellationToken cancellationToken = default);
    Task<Subscriber> AddSubscriberAsync(Subscriber subscriber, CancellationToken cancellationToken = default);
    Task UpdateSubscriberAsync(Subscriber subscriber, CancellationToken cancellationToken = default);
    Task<bool> DeleteSubscriberAsync(int id, CancellationToken cancellationToken = default);

    Task<NewsletterIssue?> GetIssueAsync(DateOnly date, CancellationToken cancellationToken = default);
    // Günün kaydını ilk alan kazanır: kayıt zaten varsa false (aynı gün ikinci gönderim engellenir).
    Task<bool> TryStartIssueAsync(NewsletterIssue issue, CancellationToken cancellationToken = default);
    Task FinishIssueAsync(DateOnly date, int sent, int failed, DateTimeOffset finishedAt, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NewsletterIssue>> GetRecentIssuesAsync(int count, CancellationToken cancellationToken = default);
}

// Bültenin bir günlük baskısı: e-postaya dönüşmeden önceki ham içerik.
// Kişisel veri İÇERMEZ: hesap defteri ve takip listesi yoktur.
public record BulletinEdition(
    DateOnly Date,
    int IssueNumber,
    DateTimeOffset GeneratedAt,
    string Headline,
    string? Paragraph,
    IReadOnlyList<MarketQuote> Quotes,
    TcmbView? Rates,
    IReadOnlyList<DisclosureView> Kap,
    IpoSnapshot Ipo,
    IReadOnlyList<NewsView> News,
    IReadOnlyList<BulletinSection>? Sections = null);

// Gazetenin bir bölümü e-postada: baş haber fotoğraflı, ardından kısa haberler.
public record BulletinSection(string Title, IReadOnlyList<FinanceManager.Application.Newspaper.Story> Stories);

public record IpoSnapshot(int InReview, IReadOnlyList<string> NewApplications, IReadOnlyList<string> Approvals);

public record SubscriberView(int Id, string Email, string? Name, bool IsActive, DateTimeOffset CreatedAt);

public record NewsletterStatus(bool EmailConfigured, string? FromAddress, int ActiveSubscribers, TimeOnly SendAt, NewsletterIssue? Today);
