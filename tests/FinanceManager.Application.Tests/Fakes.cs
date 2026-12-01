using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;
using Microsoft.Extensions.Time.Testing;

namespace FinanceManager.Application.Tests;

// Testler veritabanına dokunmaz: repository arayüzlerinin bellekte çalışan sahte (fake) sürümleri.
internal static class TestClock
{
    // Testlerde "bugün" hep 15 Mart 2026: sonuç, testin hangi gün çalıştığına bağlı olmasın.
    public static FakeTimeProvider At(int year, int month, int day)
    {
        var time = new FakeTimeProvider(new DateTimeOffset(year, month, day, 10, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        return time;
    }
}

internal sealed class InMemoryCategoryRepository(params Category[] categories) : ICategoryRepository
{
    public static InMemoryCategoryRepository Default() => new(
        new Category { Id = 1, Name = "Maaş", Type = TransactionType.Income },
        new Category { Id = 3, Name = "Market", Type = TransactionType.Expense },
        new Category { Id = 5, Name = "Kira", Type = TransactionType.Expense });

    public Category? Find(int id) => categories.FirstOrDefault(c => c.Id == id);

    public Task<IReadOnlyList<Category>> GetByTypeAsync(TransactionType type, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Category>>(categories.Where(c => c.Type == type).ToList());

    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(Find(id));
}

internal sealed class InMemoryTransactionRepository(InMemoryCategoryRepository? categories = null) : ITransactionRepository
{
    public List<Transaction> Items { get; } = [];

    private IEnumerable<Transaction> Between(DateOnly from, DateOnly to) => Items.Where(t => t.Date >= from && t.Date <= to);

    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        transaction.Id = Items.Count + 1;
        Items.Add(transaction);
        return Task.CompletedTask;
    }

    public async Task AddRangeAsync(IEnumerable<Transaction> transactions, CancellationToken cancellationToken = default)
    {
        foreach (var t in transactions) await AddAsync(t, cancellationToken);
    }

    public Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Transaction>>(Items.OrderByDescending(t => t.Date).ToList());

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.RemoveAll(t => t.Id == id) > 0);

    public Task<int> DeleteSamplesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Items.RemoveAll(t => t.IsSample));

    public Task<bool> AnyAsync(CancellationToken cancellationToken = default) => Task.FromResult(Items.Count > 0);

    public Task<bool> AnySamplesAsync(CancellationToken cancellationToken = default) => Task.FromResult(Items.Any(t => t.IsSample));

    public Task<PeriodTotals> GetTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var items = Between(from, to).ToList();
        return Task.FromResult(new PeriodTotals(
            items.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
            items.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)));
    }

    public Task<IReadOnlyList<MonthlyTotals>> GetMonthlyTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MonthlyTotals>>(Between(from, to)
            .GroupBy(t => (t.Date.Year, t.Date.Month))
            .Select(g => new MonthlyTotals(g.Key.Year, g.Key.Month,
                g.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
                g.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)))
            .ToList());

    public Task<IReadOnlyList<CategoryTotal>> GetCategoryTotalsAsync(DateOnly from, DateOnly to, TransactionType type, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CategoryTotal>>(Between(from, to)
            .Where(t => t.Type == type)
            .GroupBy(t => t.CategoryId)
            .Select(g => new CategoryTotal(g.Key, categories?.Find(g.Key)?.Name ?? "", g.Sum(t => t.Amount)))
            .ToList());

    public Task<IReadOnlyList<DailyTotal>> GetDailyTotalsAsync(DateOnly from, DateOnly to, TransactionType type, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DailyTotal>>(Between(from, to)
            .Where(t => t.Type == type)
            .GroupBy(t => t.Date)
            .Select(g => new DailyTotal(g.Key, g.Sum(t => t.Amount)))
            .OrderBy(d => d.Date)
            .ToList());
}
