using FinanceManager.Application.Common;
using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Application.PersonalFinance;

public class TransactionService(
    ITransactionRepository transactions,
    ICategoryRepository categories,
    TimeProvider timeProvider)   // "Şu an" bilgisini de dışarıdan alıyoruz: testte saati sabitleyebilelim.
{
    public const int DescriptionMaxLength = 200;

    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        // İş kuralları: veri kaydedilmeden önce burada doğrulanır.
        if (transaction.Amount <= 0)
            throw new BusinessRuleException("Tutar sıfırdan büyük olmalıdır.");

        if (string.IsNullOrWhiteSpace(transaction.Description))
            throw new BusinessRuleException("Açıklama boş olamaz.");

        if (transaction.Description.Length > DescriptionMaxLength)
            throw new BusinessRuleException($"Açıklama en fazla {DescriptionMaxLength} karakter olabilir.");

        if (transaction.Date > Today())
            throw new BusinessRuleException("İşlem tarihi gelecekte olamaz.");

        // Bu kural iki repository gerektiriyor: işlemi kaydetmeden önce kategoriyi kontrol et.
        var category = await categories.GetByIdAsync(transaction.CategoryId, cancellationToken)
            ?? throw new BusinessRuleException("Geçerli bir kategori seçilmelidir.");

        if (category.Type != transaction.Type)
            throw new BusinessRuleException($"'{category.Name}' kategorisi bu işlem türü için kullanılamaz.");

        transaction.Description = transaction.Description.Trim();
        await transactions.AddAsync(transaction, cancellationToken);
    }

    public Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default)
        => transactions.GetAllAsync(cancellationToken);

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await transactions.DeleteAsync(id, cancellationToken))
            throw new BusinessRuleException("Silinecek işlem bulunamadı.");
    }

    // Sabah panelindeki "bu ay" özeti.
    public Task<PeriodTotals> GetCurrentMonthTotalsAsync(CancellationToken cancellationToken = default)
    {
        var today = Today();
        var firstDay = new DateOnly(today.Year, today.Month, 1);
        return transactions.GetTotalsAsync(firstDay, firstDay.AddMonths(1).AddDays(-1), cancellationToken);
    }

    private DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
}
