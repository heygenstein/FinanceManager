using SabahBulteni.Domain.PersonalFinance;

namespace SabahBulteni.Application.PersonalFinance;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetByTypeAsync(TransactionType type, CancellationToken cancellationToken = default);
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
