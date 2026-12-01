namespace FinanceManager.Application.PersonalFinance;

// Raporlama için küçük, değiştirilemez (immutable) veri taşıyıcıları.
// "record": eşitlik karşılaştırması ve ToString hazır gelir; DTO'lar için idealdir.

public record MonthlyTotals(int Year, int Month, decimal Income, decimal Expense)
{
    public decimal Net => Income - Expense;
}

public record CategoryTotal(int CategoryId, string CategoryName, decimal Total);

public record DailyTotal(DateOnly Date, decimal Total);

// Ay içindeki harcama eğrisi: bu ayın ve geçen ayın aynı gününe kadarki kümülatif gider.
public record SpendingCurvePoint(int Day, decimal? Current, decimal? Previous);

public record PersonalFinanceOverview(
    PeriodTotals CurrentMonth,
    PeriodTotals PreviousMonth,
    IReadOnlyList<MonthlyTotals> LastTwelveMonths,
    IReadOnlyList<CategoryTotal> ExpenseByCategory,
    IReadOnlyList<SpendingCurvePoint> SpendingCurve,
    decimal SavingsRate,
    bool HasTransactions,
    bool HasSampleData);
