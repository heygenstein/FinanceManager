using SabahBulteni.Application.PersonalFinance;
using SabahBulteni.Domain.PersonalFinance;
using SabahBulteni.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace SabahBulteni.Infrastructure.PersonalFinance;

public class CategoryRepository(IDbContextFactory<FinanceDbContext> dbFactory) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetByTypeAsync(TransactionType type, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.Type == type)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }
}
