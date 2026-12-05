using SabahBulteni.Domain.PersonalFinance;

namespace SabahBulteni.Application.PersonalFinance;

// Primary constructor: bağımlılık DI container tarafından verilir, "new" ile oluşturulmaz.
public class CategoryService(ICategoryRepository repository)
{
    public Task<IReadOnlyList<Category>> GetByTypeAsync(TransactionType type, CancellationToken cancellationToken = default)
        => repository.GetByTypeAsync(type, cancellationToken);
}
