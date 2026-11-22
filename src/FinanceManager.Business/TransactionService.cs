using FinanceManager.DAL;
using FinanceManager.Entities;

namespace FinanceManager.Business
{
    public class TransactionService
    {
        // Veriye artık DAL üzerinden erişiyoruz (EF Core + SQL Server).
        // Faz 4'te bu "new" yerine Dependency Injection gelecek.
        private readonly TransactionRepository _repository = new();

        public void Add(Transaction transaction)
        {
            // İş kuralları: veri kaydedilmeden önce burada doğrulanır.
            if (transaction.Amount <= 0)
                throw new ArgumentException("Tutar sıfırdan büyük olmalıdır.");

            if (string.IsNullOrWhiteSpace(transaction.Description))
                throw new ArgumentException("Açıklama boş olamaz.");

            if (transaction.Date > DateTime.Now)
                throw new ArgumentException("İşlem tarihi gelecekte olamaz.");

            _repository.Add(transaction);
        }

        public IReadOnlyList<Transaction> GetAll()
        {
            return _repository.GetAll().AsReadOnly();
        }
    }
}
