using FinanceManager.DAL;
using FinanceManager.Entities;

namespace FinanceManager.Business
{
    public class CategoryService
    {
        private readonly CategoryRepository _repository = new();

        public IReadOnlyList<Category> GetByType(TransactionType type)
        {
            return _repository.GetByType(type).AsReadOnly();
        }
    }
}
