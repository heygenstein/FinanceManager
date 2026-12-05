using FinanceManager.Application.Newsletter;
using FinanceManager.Domain.Newsletter;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinanceManager.Infrastructure.Newsletter;

public class NewsletterRepository(IDbContextFactory<FinanceDbContext> dbFactory) : INewsletterRepository
{
    public async Task<IReadOnlyList<Subscriber>> GetSubscribersAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Subscribers.AsNoTracking().OrderBy(s => s.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task<Subscriber?> FindSubscriberAsync(string email, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Subscribers.AsNoTracking().FirstOrDefaultAsync(s => s.Email == email, cancellationToken);
    }

    public async Task<Subscriber> AddSubscriberAsync(Subscriber subscriber, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Subscribers.Add(subscriber);
        await db.SaveChangesAsync(cancellationToken);
        return subscriber;
    }

    public async Task UpdateSubscriberAsync(Subscriber subscriber, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Subscribers.Update(subscriber);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteSubscriberAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Subscribers.Where(s => s.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<NewsletterIssue?> GetIssueAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsletterIssues.AsNoTracking().FirstOrDefaultAsync(i => i.Date == date, cancellationToken);
    }

    public async Task<bool> TryStartIssueAsync(NewsletterIssue issue, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.NewsletterIssues.Add(issue);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;   // bugünün sayısı zaten başlatılmış
        }
    }

    public async Task FinishIssueAsync(DateOnly date, int sent, int failed, DateTimeOffset finishedAt, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.NewsletterIssues.Where(i => i.Date == date).ExecuteUpdateAsync(s => s
            .SetProperty(i => i.SentCount, sent)
            .SetProperty(i => i.FailedCount, failed)
            .SetProperty(i => i.FinishedAt, finishedAt), cancellationToken);
    }

    public async Task<IReadOnlyList<NewsletterIssue>> GetRecentIssuesAsync(int count, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsletterIssues.AsNoTracking().OrderByDescending(i => i.Date).Take(count).ToListAsync(cancellationToken);
    }
}
