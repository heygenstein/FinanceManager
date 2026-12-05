using System.Net.Mail;
using FinanceManager.Application.Common;
using FinanceManager.Domain.Newsletter;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.Newsletter;

// Arkadaşlara giden sabah bülteni: abone listesi, önizleme, deneme gönderimi ve günlük gönderim.
public class NewsletterService(
    INewsletterRepository repository,
    IBulletinComposer composer,
    IEmailSender email,
    TimeProvider time,
    ILogger<NewsletterService> logger)
{
    public static readonly TimeOnly SendAt = new(8, 30);
    // Bilgisayar 08:30'da kapalıysa, açıldığında bu saate kadar yine gönderilir; sonrası "o günün bülteni" sayılmaz.
    public static readonly TimeOnly LatestCatchUp = new(12, 0);
    public const int MaxSubscribers = 200;

    // --- Aboneler ---

    public static string NormalizeEmail(string input)
    {
        var trimmed = input.Trim();
        if (trimmed.Length is 0 or > 200 || !MailAddress.TryCreate(trimmed, out var address) || address.Address != trimmed || !address.Host.Contains('.'))
            throw new BusinessRuleException("Geçerli bir e-posta adresi girin.");
        return address.Address.ToLowerInvariant();
    }

    public async Task<IReadOnlyList<SubscriberView>> GetSubscribersAsync(CancellationToken cancellationToken = default)
        => (await repository.GetSubscribersAsync(cancellationToken))
            .Select(s => new SubscriberView(s.Id, s.Email, s.Name, s.IsActive, s.CreatedAt)).ToList();

    public async Task<int> AddSubscriberAsync(string emailAddress, string? name, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeEmail(emailAddress);
        if (await repository.FindSubscriberAsync(normalized, cancellationToken) is not null)
            throw new BusinessRuleException("Bu adres zaten listede.");
        if ((await repository.GetSubscribersAsync(cancellationToken)).Count >= MaxSubscribers)
            throw new BusinessRuleException($"Listede en fazla {MaxSubscribers} adres olabilir.");

        var subscriber = await repository.AddSubscriberAsync(new Subscriber
        {
            Email = normalized,
            Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim()[..Math.Min(name.Trim().Length, 80)],
            IsActive = true,
            CreatedAt = time.GetUtcNow()
        }, cancellationToken);
        return subscriber.Id;
    }

    public async Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var subscriber = (await repository.GetSubscribersAsync(cancellationToken)).FirstOrDefault(s => s.Id == id)
                         ?? throw new BusinessRuleException("Abone bulunamadı.");
        subscriber.IsActive = isActive;
        await repository.UpdateSubscriberAsync(subscriber, cancellationToken);
    }

    public async Task RemoveSubscriberAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await repository.DeleteSubscriberAsync(id, cancellationToken)) throw new BusinessRuleException("Abone bulunamadı.");
    }

    // --- Önizleme ve gönderim ---

    public async Task<string> PreviewHtmlAsync(CancellationToken cancellationToken = default)
        => BulletinRenderer.Html(await composer.ComposeAsync(cancellationToken));

    // Sadece gönderen adrese (kendine) gider; günlük kaydı etkilemez.
    public async Task SendTestAsync(CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        var edition = await composer.ComposeAsync(cancellationToken);
        await email.SendAsync(new EmailMessage(email.FromAddress!, "[Deneme] " + BulletinRenderer.Subject(edition),
            BulletinRenderer.Html(edition), BulletinRenderer.Text(edition)), cancellationToken);
    }

    // Günün bültenini tüm aktif abonelere gönderir. Bugün zaten gönderildiyse hiçbir şey yapmaz.
    public async Task<int> SendDailyAsync(CancellationToken cancellationToken = default)
    {
        if (!email.IsConfigured)
        {
            logger.LogInformation("Sabah bülteni gönderilmedi: e-posta ayarlı değil");
            return 0;
        }
        var subscribers = (await repository.GetSubscribersAsync(cancellationToken)).Where(s => s.IsActive).ToList();
        if (subscribers.Count == 0) return 0;

        var edition = await composer.ComposeAsync(cancellationToken);
        var subject = BulletinRenderer.Subject(edition);

        // Günün kaydını önce al: uygulama aynı anda iki kez tetiklense de yalnızca biri gönderir.
        if (!await repository.TryStartIssueAsync(new NewsletterIssue
            {
                Date = edition.Date, IssueNumber = edition.IssueNumber, Subject = subject, StartedAt = time.GetUtcNow()
            }, cancellationToken))
            return 0;

        var html = BulletinRenderer.Html(edition);
        var text = BulletinRenderer.Text(edition);
        int sent = 0, failed = 0;

        // Herkese ayrı e-posta: alıcılar birbirinin adresini görmez.
        foreach (var s in subscribers)
        {
            try
            {
                await email.SendAsync(new EmailMessage(s.Email, subject, html, text), cancellationToken);
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed++;
                // Adres log'a yazılmaz; yalnızca abone numarası.
                logger.LogWarning(ex, "Bülten {SubscriberId} numaralı aboneye gönderilemedi", s.Id);
            }
        }

        await repository.FinishIssueAsync(edition.Date, sent, failed, time.GetUtcNow(), cancellationToken);
        logger.LogInformation("Sabah bülteni gönderildi: {Sent} başarılı, {Failed} başarısız", sent, failed);
        return sent;
    }

    // 08:30 ile 12:00 arasındaysak ve bugün gönderilmediyse gönder (bilgisayar geç açıldığında).
    public static bool IsDue(TimeOnly now) => now >= SendAt && now < LatestCatchUp;

    public async Task<int> SendIfDueAsync(CancellationToken cancellationToken = default)
        => IsDue(TimeOnly.FromDateTime(time.GetLocalNow().DateTime)) ? await SendDailyAsync(cancellationToken) : 0;

    public async Task<NewsletterStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var active = (await repository.GetSubscribersAsync(cancellationToken)).Count(s => s.IsActive);
        return new NewsletterStatus(email.IsConfigured, email.FromAddress, active, SendAt, await repository.GetIssueAsync(today, cancellationToken));
    }

    public Task<IReadOnlyList<NewsletterIssue>> GetRecentIssuesAsync(CancellationToken cancellationToken = default)
        => repository.GetRecentIssuesAsync(14, cancellationToken);

    private void EnsureConfigured()
    {
        if (!email.IsConfigured)
            throw new BusinessRuleException("E-posta ayarlı değil. Bülten sayfasındaki kurulum adımlarına bakın.");
    }
}

// Hangfire çağırır; sınıf Hangfire'ı bilmez.
public class NewsletterJobs(NewsletterService newsletter)
{
    public Task<int> SendDailyAsync(CancellationToken cancellationToken) => newsletter.SendDailyAsync(cancellationToken);
    public Task<int> SendIfDueAsync(CancellationToken cancellationToken) => newsletter.SendIfDueAsync(cancellationToken);
}
