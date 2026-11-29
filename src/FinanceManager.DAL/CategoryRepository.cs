using FinanceManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.DAL
{
    public class CategoryRepository
    {
        public List<Category> GetByType(TransactionType type)
        {
            using var db = new FinanceDbContext();
            return db.Categories
                .AsNoTracking()
                .Where(c => c.Type == type)   // WHERE [Type] = @type
                .OrderBy(c => c.Name)
                .ToList();
        }

        public Category? GetById(int id)
        {
            using var db = new FinanceDbContext();
            return db.Categories.AsNoTracking().FirstOrDefault(c => c.Id == id);
        }
    }
}
