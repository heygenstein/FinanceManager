using FinanceManager.Application.Common;
using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;
using Microsoft.Extensions.Time.Testing;

namespace FinanceManager.Application.Tests.PersonalFinance;

// Bu testler veritabanına hiç dokunmaz: repository'lerin yerine bellekte çalışan
// sahte (fake) sınıflar veriyoruz. Application katmanının arayüzlere bağımlı olmasının
// (Dependency Inversion) en somut faydası budur.
public class TransactionServiceTests
{
    // Testlerde "bugün" hep 15 Mart 2026: sonuç, testin hangi gün çalıştığına bağlı olmasın.
    private static readonly DateTimeOffset Now = new(2026, 3, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTransactionRepository _transactions = new();
    private readonly FakeCategoryRepository _categories = new(
        new Category { Id = 1, Name = "Maaş", Type = TransactionType.Income },
        new Category { Id = 3, Name = "Market", Type = TransactionType.Expense });

    private TransactionService CreateService()
    {
        var time = new FakeTimeProvider(Now);
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        return new TransactionService(_transactions, _categories, time);
    }

    private static Transaction ValidExpense() => new()
    {
        Amount = 250m,
        Type = TransactionType.Expense,
        Date = new DateOnly(2026, 3, 14),
        Description = "  Haftalık market  ",
        CategoryId = 3
    };

    [Fact]
    public async Task AddAsync_ValidTransaction_IsSavedWithTrimmedDescription()
    {
        await CreateService().AddAsync(ValidExpense());

        var saved = Assert.Single(_transactions.Items);
        Assert.Equal("Haftalık market", saved.Description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task AddAsync_NonPositiveAmount_Throws(decimal amount)
    {
        var transaction = ValidExpense();
        transaction.Amount = amount;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(transaction));
        Assert.Contains("Tutar", ex.Message);
        Assert.Empty(_transactions.Items);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddAsync_EmptyDescription_Throws(string description)
    {
        var transaction = ValidExpense();
        transaction.Description = description;

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(transaction));
    }

    [Fact]
    public async Task AddAsync_TooLongDescription_Throws()
    {
        var transaction = ValidExpense();
        transaction.Description = new string('a', TransactionService.DescriptionMaxLength + 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(transaction));
    }

    [Fact]
    public async Task AddAsync_FutureDate_Throws()
    {
        var transaction = ValidExpense();
        transaction.Date = new DateOnly(2026, 3, 16);   // "bugün" 15 Mart

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(transaction));
    }

    [Fact]
    public async Task AddAsync_Today_IsAllowed()
    {
        var transaction = ValidExpense();
        transaction.Date = new DateOnly(2026, 3, 15);

        await CreateService().AddAsync(transaction);

        Assert.Single(_transactions.Items);
    }

    [Fact]
    public async Task AddAsync_UnknownCategory_Throws()
    {
        var transaction = ValidExpense();
        transaction.CategoryId = 99;

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(transaction));
    }

    [Fact]
    public async Task AddAsync_CategoryTypeMismatch_Throws()
    {
        var transaction = ValidExpense();
        transaction.CategoryId = 1;   // "Maaş" bir gelir kategorisi, işlem ise gider

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().AddAsync(transaction));
        Assert.Contains("Maaş", ex.Message);
    }

    [Fact]
    public async Task DeleteAsync_MissingTransaction_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(42));
    }

    [Fact]
    public async Task GetCurrentMonthTotalsAsync_AsksForWholeCurrentMonth()
    {
        await CreateService().GetCurrentMonthTotalsAsync();

        Assert.Equal((new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)), _transactions.LastTotalsRange);
    }

    // --- Sahte repository'ler ---

    private sealed class FakeTransactionRepository : ITransactionRepository
    {
        public List<Transaction> Items { get; } = [];
        public (DateOnly From, DateOnly To)? LastTotalsRange { get; private set; }

        public Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
        {
            transaction.Id = Items.Count + 1;
            Items.Add(transaction);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Transaction>>(Items);

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Items.RemoveAll(t => t.Id == id) > 0);

        public Task<PeriodTotals> GetTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            LastTotalsRange = (from, to);
            return Task.FromResult(new PeriodTotals(0, 0));
        }
    }

    private sealed class FakeCategoryRepository(params Category[] categories) : ICategoryRepository
    {
        public Task<IReadOnlyList<Category>> GetByTypeAsync(TransactionType type, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Category>>(categories.Where(c => c.Type == type).ToList());

        public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(categories.FirstOrDefault(c => c.Id == id));
    }
}
