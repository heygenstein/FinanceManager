using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.Tests.PersonalFinance;

public class OverviewServiceTests
{
    private readonly InMemoryTransactionRepository _transactions = new(InMemoryCategoryRepository.Default());

    // "Bugün" 10 Mart 2026
    private OverviewService CreateService() => new(_transactions, TestClock.At(2026, 3, 10));

    private void Add(int month, int day, TransactionType type, decimal amount, int categoryId = 3)
        => _transactions.Items.Add(new Transaction
        {
            Date = new DateOnly(2026, month, day), Type = type, Amount = amount,
            CategoryId = type == TransactionType.Income ? 1 : categoryId, Description = "x"
        });

    [Fact]
    public async Task GetAsync_NoData_ReturnsTwelveEmptyMonthsEndingThisMonth()
    {
        var overview = await CreateService().GetAsync();

        Assert.False(overview.HasTransactions);
        Assert.Equal(12, overview.LastTwelveMonths.Count);
        Assert.Equal((2025, 4), (overview.LastTwelveMonths[0].Year, overview.LastTwelveMonths[0].Month));
        Assert.Equal((2026, 3), (overview.LastTwelveMonths[^1].Year, overview.LastTwelveMonths[^1].Month));
        Assert.All(overview.LastTwelveMonths, m => Assert.Equal(0, m.Income + m.Expense));
    }

    [Fact]
    public async Task GetAsync_ComputesCurrentAndPreviousMonthAndSavingsRate()
    {
        Add(3, 1, TransactionType.Income, 10_000);
        Add(3, 5, TransactionType.Expense, 2_500);
        Add(2, 10, TransactionType.Expense, 4_000);

        var overview = await CreateService().GetAsync();

        Assert.Equal(new PeriodTotals(10_000, 2_500), overview.CurrentMonth);
        Assert.Equal(new PeriodTotals(0, 4_000), overview.PreviousMonth);
        Assert.Equal(75.0m, overview.SavingsRate);   // (10.000 - 2.500) / 10.000
    }

    [Fact]
    public async Task GetAsync_SpendingCurveIsCumulativeAndStopsAtToday()
    {
        Add(3, 2, TransactionType.Expense, 100);
        Add(3, 4, TransactionType.Expense, 50);
        Add(2, 1, TransactionType.Expense, 70);

        var curve = (await CreateService().GetAsync()).SpendingCurve;

        Assert.Equal(0, curve[0].Current);        // 1 Mart
        Assert.Equal(100, curve[1].Current);      // 2 Mart
        Assert.Equal(150, curve[9].Current);      // 10 Mart (bugün)
        Assert.Null(curve[10].Current);           // 11 Mart: gelecek, çizilmez
        Assert.Equal(70, curve[27].Previous);     // 28 Şubat: geçen ayın son günü
        Assert.Null(curve[28].Previous);          // Şubat'ın 29'u yok
    }

    [Fact]
    public async Task GetAsync_ExpenseByCategoryIsSortedDescending()
    {
        Add(3, 2, TransactionType.Expense, 100, categoryId: 3);
        Add(3, 3, TransactionType.Expense, 900, categoryId: 5);

        var categories = (await CreateService().GetAsync()).ExpenseByCategory;

        Assert.Equal(["Kira", "Market"], categories.Select(c => c.CategoryName));
    }
}
