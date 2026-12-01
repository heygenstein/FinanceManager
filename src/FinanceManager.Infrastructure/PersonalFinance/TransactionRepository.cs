using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.PersonalFinance;

// Repository: Transaction verisine erişimin tek kapısı.
//
// Neden IDbContextFactory? Blazor Server'da bir kullanıcı bağlantısı (circuit) uzun yaşar.
// Tek bir DbContext'i bu süre boyunca paylaşmak, aynı anda iki sorgu çalıştığında hata verir.
// Bu yüzden eskisi gibi "işlem başına aç, işin bitince kapat" yapıyoruz; sadece artık
// DbContext'i "new" ile değil, DI'dan gelen fabrikayla oluşturuyoruz.
public class TransactionRepository(IDbContextFactory<FinanceDbContext> dbFactory) : ITransactionRepository
{
    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Transactions.Add(transaction);              // sadece "eklenecek" diye işaretler (tracking)
        await db.SaveChangesAsync(cancellationToken);  // asıl INSERT burada gider; Id'yi veritabanı üretir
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
        var deleted = await db.Transactions.Where(t => t.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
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
}
