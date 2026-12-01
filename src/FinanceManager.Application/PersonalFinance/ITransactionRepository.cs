using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.PersonalFinance;

// Bağımlılığın tersine çevrilmesi (Dependency Inversion):
// Application katmanı "neye ihtiyacı olduğunu" bu arayüzle söyler,
// Infrastructure katmanı ise "nasıl yapılacağını" (EF Core + PostgreSQL) uygular.
// Böylece Application, veritabanından habersizdir ve test edilebilir.
public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<PeriodTotals> GetTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
