using FinanceManager.Application.Ipo;
using FinanceManager.Domain.Ipo;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Ipo;

public class IpoRepository(IDbContextFactory<FinanceDbContext> dbFactory) : IIpoRepository
{
    public async Task<IReadOnlyList<IpoApplication>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.IpoApplications.AsNoTracking().ToListAsync(cancellationToken);
    }

    // Id'si 0 olanlar yeni (INSERT), diğerleri mevcut (UPDATE). Liste ~150 satır; tek SaveChanges yeterli.
    public async Task SaveAsync(IReadOnlyList<IpoApplication> applications, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.IpoApplications.AddRange(applications.Where(a => a.Id == 0));
        db.IpoApplications.UpdateRange(applications.Where(a => a.Id != 0));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsBulletinProcessedAsync(string no, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.SpkBulletins.AnyAsync(b => b.No == no, cancellationToken);
    }

    public async Task AddBulletinAsync(SpkBulletin bulletin, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.SpkBulletins.Add(bulletin);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SpkBulletin>> GetRecentBulletinsAsync(int count, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.SpkBulletins.AsNoTracking()
            .OrderByDescending(b => b.Date).ThenByDescending(b => b.No)
            .Take(count)
            .ToListAsync(cancellationToken);
    }
}
