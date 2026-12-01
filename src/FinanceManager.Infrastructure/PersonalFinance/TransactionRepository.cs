using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.PersonalFinance;

// Repository: Transaction verisine erişimin tek kapısı.
// Her metot kendi kısa ömürlü DbContext'ini fabrikadan alır ("işlem başına aç, işin bitince kapat").
public class TransactionRepository(IDbContextFactory<FinanceDbContext> dbFactory) : ITransactionRepository
{
    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Transactions.Add(transaction);              // sadece "eklenecek" diye işaretler (tracking)
        await db.SaveChangesAsync(cancellationToken);  // asıl INSERT burada gider; Id'yi veritabanı üretir
    }

    public async Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Transactions.AddRange(transactions);
        await db.SaveChangesAsync(cancellationToken);  // EF Core bunları toplu (batch) INSERT olarak gönderir
    }

    public async Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Transactions
            .AsNoTracking()                  // sadece okuyacağız, değişiklik izlemeye gerek yok
            .Include(t => t.Category)        // Category'yi de doldur -> SQL'de JOIN
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        // ExecuteDeleteAsync: önce okuyup sonra silmek yerine doğrudan tek bir DELETE çalıştırır.
        return await db.Transactions.Where(t => t.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<int> DeleteSamplesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Transactions.Where(t => t.IsSample).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Transactions.AnyAsync(cancellationToken);
    }

    public async Task<bool> AnySamplesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Transactions.AnyAsync(t => t.IsSample, cancellationToken);
    }

    public async Task<PeriodTotals> GetTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        // Toplama işini veritabanına yaptırıyoruz (GROUP BY + SUM); tüm satırları belleğe çekmiyoruz.
        var sums = await db.Transactions
            .Where(t => t.Date >= from && t.Date <= to)
            .GroupBy(t => t.Type)
            .Select(g => new { Type = g.Key, Total = g.Sum(t => t.Amount) })
            .ToListAsync(cancellationToken);

        decimal SumOf(TransactionType type) => sums.FirstOrDefault(s => s.Type == type)?.Total ?? 0m;
        return new PeriodTotals(SumOf(TransactionType.Income), SumOf(TransactionType.Expense));
    }

    public async Task<IReadOnlyList<MonthlyTotals>> GetMonthlyTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        // GROUP BY yıl, ay, tür -> PostgreSQL'de date_part('year', date) vb.
        var rows = await db.Transactions
            .Where(t => t.Date >= from && t.Date <= to)
            .GroupBy(t => new { t.Date.Year, t.Date.Month, t.Type })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Type, Total = g.Sum(t => t.Amount) })
            .ToListAsync(cancellationToken);

        // Gelir ve gider satırlarını aynı ay altında birleştir (bellekte, artık az sayıda satır var).
        return rows
            .GroupBy(r => new { r.Year, r.Month })
            .Select(g => new MonthlyTotals(
                g.Key.Year,
                g.Key.Month,
                g.Where(r => r.Type == TransactionType.Income).Sum(r => r.Total),
                g.Where(r => r.Type == TransactionType.Expense).Sum(r => r.Total)))
            .OrderBy(m => m.Year).ThenBy(m => m.Month)
            .ToList();
    }

    public async Task<IReadOnlyList<CategoryTotal>> GetCategoryTotalsAsync(
        DateOnly from, DateOnly to, TransactionType type, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Transactions
            .Where(t => t.Type == type && t.Date >= from && t.Date <= to)
            .GroupBy(t => new { t.CategoryId, t.Category!.Name })
            .Select(g => new CategoryTotal(g.Key.CategoryId, g.Key.Name, g.Sum(t => t.Amount)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(
        DateOnly from, DateOnly to, TransactionType type, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Transactions
            .Where(t => t.Type == type && t.Date >= from && t.Date <= to)
            .GroupBy(t => t.Date)
            // Sıralama, nesneye dönüştürmeden (Select) ÖNCE yapılmalı: EF Core,
            // "new DailyTotal(...).Date" ifadesini SQL'e çeviremez ama "g.Key"i çevirebilir.
            .OrderBy(g => g.Key)
            .Select(g => new DailyTotal(g.Key, g.Sum(t => t.Amount)))
            .ToListAsync(cancellationToken);
    }
}
