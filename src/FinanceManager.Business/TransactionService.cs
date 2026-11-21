using FinanceManager.Entities;

namespace FinanceManager.Business
{
    public class TransactionService
    {
        // Şimdilik veritabanı yok: işlemleri bellekte bir listede tutuyoruz.
        // Faz 3-4'te bu listenin yerini DAL (EF Core + SQL Server) alacak.
        private readonly List<Transaction> _transactions = new();
        private int _nextId = 1;

        public void Add(Transaction transaction)
        {
            // İş kuralları: veri kaydedilmeden önce burada doğrulanır.
            if (transaction.Amount <= 0)
                throw new ArgumentException("Tutar sıfırdan büyük olmalıdır.");

            if (string.IsNullOrWhiteSpace(transaction.Description))
                throw new ArgumentException("Açıklama boş olamaz.");

            if (transaction.Date > DateTime.Now)
                throw new ArgumentException("İşlem tarihi gelecekte olamaz.");

            transaction.Id = _nextId++;
            _transactions.Add(transaction);
        }

        public IReadOnlyList<Transaction> GetAll()
        {
            return _transactions.AsReadOnly();
        }
    }
}
