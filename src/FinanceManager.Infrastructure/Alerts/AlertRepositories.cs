using FinanceManager.Application.Alerts;
using FinanceManager.Domain.Alerts;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinanceManager.Infrastructure.Alerts;

public class AlertRepository(IDbContextFactory<FinanceDbContext> dbFactory) : IAlertRepository
{
    public async Task<IReadOnlyList<AlertRule>> GetRulesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.AlertRules.AsNoTracking().OrderBy(r => r.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task<AlertRule?> GetRuleAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.AlertRules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<AlertRule> AddRuleAsync(AlertRule rule, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.AlertRules.Add(rule);
        await db.SaveChangesAsync(cancellationToken);
        return rule;
    }

    public async Task UpdateRuleAsync(AlertRule rule, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.AlertRules.Update(rule);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteRuleAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.AlertRules.Where(r => r.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }
}

public class NotificationRepository(IDbContextFactory<FinanceDbContext> dbFactory) : INotificationRepository
{
    public async Task<bool> AddIfNewAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        if (await db.Notifications.AnyAsync(n => n.DedupKey == notification.DedupKey, cancellationToken)) return false;

        db.Notifications.Add(notification);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // İki iş aynı anda aynı olayı yazmaya çalıştı: biri kazandı, diğeri sessizce vazgeçer.
            return false;
        }
    }

    public async Task<IReadOnlyList<Notification>> GetLatestAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Notifications.AsNoTracking().OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<int> CountUnreadAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Notifications.CountAsync(n => n.ReadAt == null, cancellationToken);
    }

    public async Task MarkAllReadAsync(DateTimeOffset readAt, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Notifications.Where(n => n.ReadAt == null).ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, readAt), cancellationToken);
    }

    public async Task<IReadOnlyList<Notification>> GetUnsentAsync(DateTimeOffset since, int limit, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Notifications.AsNoTracking()
            .Where(n => n.SentToTelegramAt == null && n.CreatedAt >= since)
            .OrderBy(n => n.CreatedAt).ThenBy(n => n.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkSentAsync(long id, DateTimeOffset sentAt, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Notifications.Where(n => n.Id == id).ExecuteUpdateAsync(s => s.SetProperty(n => n.SentToTelegramAt, sentAt), cancellationToken);
    }
}
