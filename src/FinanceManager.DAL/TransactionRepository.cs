using FinanceManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.DAL
{
    // Repository: Transaction verisine erişimin tek kapısı.
    // Business katmanı SQL'i, EF Core'u, DbContext'i bilmez; sadece bu metotları çağırır.
    public class TransactionRepository
    {
        public void Add(Transaction transaction)
        {
            // DbContext kısa ömürlüdür: işlem başına aç, işin bitince kapat (using).
            using var db = new FinanceDbContext();
            db.Transactions.Add(transaction);   // sadece "eklenecek" diye işaretler (tracking)
            db.SaveChanges();                   // asıl INSERT burada SQL Server'a gider; Id'yi SQL üretir
        }

        public List<Transaction> GetAll()
        {
            using var db = new FinanceDbContext();
            return db.Transactions
                .AsNoTracking()                 // sadece okuyacağız, değişiklik izlemeye gerek yok
                .Include(t => t.Category)       // Category navigation'ını da doldur -> SQL'de INNER JOIN
                .OrderByDescending(t => t.Date) // ORDER BY [Date] DESC
                .ToList();                      // sorgu SQL'e çevrilip burada çalıştırılır
        }
    }
}
