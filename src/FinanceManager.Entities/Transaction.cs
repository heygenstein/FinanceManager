namespace FinanceManager.Entities
{
    public class Transaction
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public TransactionType Type { get; set; }
        public DateTime Date { get; set; }
        public string Description { get; set; } = string.Empty;

        // Foreign Key: veritabanında gerçek bir sütun (Transactions.CategoryId -> Categories.Id).
        public int CategoryId { get; set; }

        // Navigation property: ilişkili Category nesnesi. Veritabanında sütun DEĞİLDİR;
        // EF Core sorguda Include() ile istenirse doldurur, aksi halde null kalır.
        public Category? Category { get; set; }
    }
}
