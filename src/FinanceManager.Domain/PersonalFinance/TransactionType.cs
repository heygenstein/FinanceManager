namespace FinanceManager.Domain.PersonalFinance;

// Veritabanında int olarak saklanır. Değerleri açıkça yazıyoruz:
// sıralama değişse bile mevcut kayıtların anlamı bozulmasın.
public enum TransactionType
{
    Income = 0,
    Expense = 1
}
