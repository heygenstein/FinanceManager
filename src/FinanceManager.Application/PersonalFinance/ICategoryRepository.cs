using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.PersonalFinance;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetByTypeAsync(TransactionType type, CancellationToken cancellationToken = default);
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
