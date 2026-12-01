using FinanceManager.Application.Common;
using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.PersonalFinance;

// Arayüzü boş görmemek için gerçekçi örnek veri üretir (son 6 ay).
// Tüm kayıtlar IsSample = true ile işaretlenir; "Örnek verileri temizle" sadece bunları siler.
public class SampleDataService(ITransactionRepository transactions, TimeProvider timeProvider)
{
    // Seed kategorilerinin Id'leri (bkz. CategoryConfiguration)
    private const int Salary = 1, OtherIncome = 2, Groceries = 3, Bills = 4, Rent = 5, Transport = 6, OtherExpense = 7;

    public async Task<int> GenerateAsync(CancellationToken cancellationToken = default)
    {
        if (await transactions.AnySamplesAsync(cancellationToken))
            throw new BusinessRuleException("Örnek veriler zaten yüklü.");

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var random = new Random(2026);   // sabit tohum: her seferinde aynı veri
        var items = new List<Transaction>();

        void Add(DateOnly date, TransactionType type, int categoryId, decimal amount, string description)
        {
            if (date > today) return;
            items.Add(new Transaction
            {
                Date = date, Type = type, CategoryId = categoryId,
                Amount = Math.Round(amount, 2), Description = description, IsSample = true
            });
        }

        decimal Between(decimal min, decimal max) => min + (decimal)random.NextDouble() * (max - min);

        string[] markets = ["Migros", "A101", "BİM", "Şok", "CarrefourSA", "Pazar alışverişi"];
        string[] others = ["Kahve", "Kitap", "Sinema", "Restoran", "Giyim", "Eczane", "Spor salonu"];

        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-5);
        for (var m = 0; m < 6; m++)
        {
            var month = firstMonth.AddMonths(m);
            var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
            DateOnly Day(int d) => month.AddDays(Math.Min(d, daysInMonth) - 1);

            Add(Day(1), TransactionType.Income, Salary, 92_000m + m * 1_500m, "Maaş");
            if (random.NextDouble() < 0.5)
                Add(Day(random.Next(10, 25)), TransactionType.Income, OtherIncome, Between(3_000, 12_000), "Serbest proje ödemesi");

            Add(Day(3), TransactionType.Expense, Rent, 27_500m, "Kira");
            Add(Day(8), TransactionType.Expense, Bills, Between(900, 1_600), "Elektrik faturası");
            Add(Day(12), TransactionType.Expense, Bills, Between(450, 1_900), "Doğalgaz faturası");
            Add(Day(15), TransactionType.Expense, Bills, 599m, "İnternet");
            Add(Day(18), TransactionType.Expense, Bills, Between(350, 600), "Su faturası");

            for (var d = 2; d <= daysInMonth; d += random.Next(3, 6))
                Add(Day(d), TransactionType.Expense, Groceries, Between(650, 3_800), markets[random.Next(markets.Length)]);

            for (var d = 1; d <= daysInMonth; d += random.Next(2, 5))
                Add(Day(d), TransactionType.Expense, Transport, Between(60, 420), random.NextDouble() < 0.7 ? "İstanbulkart" : "Akaryakıt");

            for (var i = 0; i < random.Next(4, 8); i++)
                Add(Day(random.Next(1, daysInMonth + 1)), TransactionType.Expense, OtherExpense, Between(150, 2_500), others[random.Next(others.Length)]);
        }

        await transactions.AddRangeAsync(items, cancellationToken);
        return items.Count;
    }

    public Task<int> ClearAsync(CancellationToken cancellationToken = default)
        => transactions.DeleteSamplesAsync(cancellationToken);
}
