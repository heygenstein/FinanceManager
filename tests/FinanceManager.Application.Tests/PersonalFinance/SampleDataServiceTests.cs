using FinanceManager.Application.Common;
using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.Tests.PersonalFinance;

public class SampleDataServiceTests
{
    private readonly InMemoryTransactionRepository _transactions = new();
    private SampleDataService CreateService() => new(_transactions, TestClock.At(2026, 3, 15));

    [Fact]
    public async Task GenerateAsync_CreatesOnlyPastSampleTransactions()
    {
        var count = await CreateService().GenerateAsync();

        Assert.True(count > 100);
        Assert.All(_transactions.Items, t => Assert.True(t.IsSample));
        Assert.All(_transactions.Items, t => Assert.True(t.Date <= new DateOnly(2026, 3, 15)));
        Assert.Equal(new DateOnly(2025, 10, 1), _transactions.Items.Min(t => t.Date));
    }

    [Fact]
    public async Task GenerateAsync_Twice_Throws()
    {
        await CreateService().GenerateAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().GenerateAsync());
    }

    [Fact]
    public async Task ClearAsync_RemovesOnlySamples()
    {
        _transactions.Items.Add(new Transaction { Id = 999, Description = "Gerçek kayıt", Type = TransactionType.Expense, Amount = 1 });
        await CreateService().GenerateAsync();

        await CreateService().ClearAsync();

        var remaining = Assert.Single(_transactions.Items);
        Assert.Equal("Gerçek kayıt", remaining.Description);
    }
}
