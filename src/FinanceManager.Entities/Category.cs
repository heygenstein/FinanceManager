namespace FinanceManager.Entities
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // Bir kategori ya gelir ya gider kategorisidir ("Maaş" gelir, "Market" gider).
        public TransactionType Type { get; set; }

        // Navigation property (1-N ilişkinin "çok" tarafı):
        // Bu kategoriye ait tüm işlemler. Veritabanında sütun DEĞİLDİR.
        public List<Transaction> Transactions { get; set; } = new();
    }
}
