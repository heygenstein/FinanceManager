namespace FinanceManager.Application.PersonalFinance;

// Bir dönemin (ör. bu ay) gelir ve gider toplamı.
public record PeriodTotals(decimal Income, decimal Expense)
{
    public decimal Net => Income - Expense;
}
