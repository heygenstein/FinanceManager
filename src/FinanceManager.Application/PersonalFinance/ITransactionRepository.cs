using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.PersonalFinance;

// Bağımlılığın tersine çevrilmesi (Dependency Inversion):
// Application katmanı "neye ihtiyacı olduğunu" bu arayüzle söyler,
// Infrastructure katmanı ise "nasıl yapılacağını" (EF Core + PostgreSQL) uygular.
// Böylece Application, veritabanından habersizdir ve test edilebilir.
public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<int> DeleteSamplesAsync(CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
    Task<bool> AnySamplesAsync(CancellationToken cancellationToken = default);

    // Raporlama sorguları: toplama işini veritabanı yapar.
    Task<PeriodTotals> GetTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonthlyTotals>> GetMonthlyTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryTotal>> GetCategoryTotalsAsync(DateOnly from, DateOnly to, TransactionType type, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(DateOnly from, DateOnly to, TransactionType type, CancellationToken cancellationToken = default);
}
