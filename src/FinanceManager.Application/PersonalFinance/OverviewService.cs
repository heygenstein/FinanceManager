using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.PersonalFinance;

// Sabah panelinin kişisel finans bölümü için tüm özet verileri tek seferde hazırlar.
public class OverviewService(ITransactionRepository transactions, TimeProvider timeProvider)
{
    public async Task<PersonalFinanceOverview> GetAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var previousStart = monthStart.AddMonths(-1);
        var previousEnd = monthStart.AddDays(-1);
        var yearStart = monthStart.AddMonths(-11);

        var current = await transactions.GetTotalsAsync(monthStart, monthEnd, cancellationToken);
        var previous = await transactions.GetTotalsAsync(previousStart, previousEnd, cancellationToken);
        var monthly = await transactions.GetMonthlyTotalsAsync(yearStart, monthEnd, cancellationToken);
        var byCategory = await transactions.GetCategoryTotalsAsync(monthStart, monthEnd, TransactionType.Expense, cancellationToken);
        var currentDaily = await transactions.GetDailyTotalsAsync(monthStart, today, TransactionType.Expense, cancellationToken);
        var previousDaily = await transactions.GetDailyTotalsAsync(previousStart, previousEnd, TransactionType.Expense, cancellationToken);

        return new PersonalFinanceOverview(
            CurrentMonth: current,
            PreviousMonth: previous,
            LastTwelveMonths: FillMissingMonths(monthly, yearStart, 12),
            ExpenseByCategory: byCategory.OrderByDescending(c => c.Total).ToList(),
            SpendingCurve: BuildSpendingCurve(currentDaily, previousDaily, today.Day, previousEnd.Day),
            SavingsRate: current.Income > 0 ? Math.Round(current.Net / current.Income * 100, 1) : 0,
            HasTransactions: await transactions.AnyAsync(cancellationToken),
            HasSampleData: await transactions.AnySamplesAsync(cancellationToken));
    }

    // Hiç işlem olmayan aylar da grafikte 0 olarak görünsün (boşluk olmasın).
    private static List<MonthlyTotals> FillMissingMonths(IReadOnlyList<MonthlyTotals> months, DateOnly start, int count)
    {
        var result = new List<MonthlyTotals>(count);
        for (var i = 0; i < count; i++)
        {
            var month = start.AddMonths(i);
            result.Add(months.FirstOrDefault(m => m.Year == month.Year && m.Month == month.Month)
                       ?? new MonthlyTotals(month.Year, month.Month, 0, 0));
        }
        return result;
    }

    // Günlük giderleri birikimli (kümülatif) toplama çevirir: "ayın 12'sine kadar ne kadar harcadım?"
    private static List<SpendingCurvePoint> BuildSpendingCurve(
        IReadOnlyList<DailyTotal> currentDaily, IReadOnlyList<DailyTotal> previousDaily, int todayDay, int previousMonthDays)
    {
        var days = Math.Max(31, previousMonthDays);
        var points = new List<SpendingCurvePoint>(days);
        decimal currentSum = 0, previousSum = 0;

        for (var day = 1; day <= days; day++)
        {
            currentSum += currentDaily.Where(d => d.Date.Day == day).Sum(d => d.Total);
            previousSum += previousDaily.Where(d => d.Date.Day == day).Sum(d => d.Total);

            points.Add(new SpendingCurvePoint(
                day,
                day <= todayDay ? currentSum : null,             // gelecek günler için çizgi çizilmesin
                day <= previousMonthDays ? previousSum : null));
        }
        return points;
    }
}
