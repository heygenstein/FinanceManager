using FinanceManager.Application.Common;
using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.Tests.PersonalFinance;

// Bu testler veritabanına hiç dokunmaz: repository'lerin yerine bellekte çalışan
// sahte (fake) sınıflar veriyoruz (bkz. Fakes.cs). Application katmanının arayüzlere
// bağımlı olmasının (Dependency Inversion) en somut faydası budur.
public class TransactionServiceTests
{
    private readonly InMemoryCategoryRepository _categories = InMemoryCategoryRepository.Default();
    private readonly InMemoryTransactionRepository _transactions;

    public TransactionServiceTests() => _transactions = new InMemoryTransactionRepository(_categories);

    // "Bugün" 15 Mart 2026
    private TransactionService CreateService() => new(_transactions, _categories, TestClock.At(2026, 3, 15));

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
        Assert.False(saved.IsSample);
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
        transaction.Date = new DateOnly(2026, 3, 16);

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
    public async Task GetCurrentMonthTotalsAsync_CountsOnlyCurrentMonth()
    {
        _transactions.Items.AddRange(
        [
            new() { Date = new(2026, 3, 1), Type = TransactionType.Income, Amount = 1000, CategoryId = 1 },
            new() { Date = new(2026, 3, 31), Type = TransactionType.Expense, Amount = 300, CategoryId = 3 },
            new() { Date = new(2026, 2, 28), Type = TransactionType.Expense, Amount = 999, CategoryId = 3 },
        ]);

        var totals = await CreateService().GetCurrentMonthTotalsAsync();

        Assert.Equal(new PeriodTotals(1000, 300), totals);
        Assert.Equal(700, totals.Net);
    }
}
