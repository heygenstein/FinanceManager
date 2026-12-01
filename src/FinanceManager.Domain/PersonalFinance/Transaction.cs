namespace FinanceManager.Domain.PersonalFinance;

public class Transaction
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }

    // DateOnly: bir harcamanın "saati" yok, sadece günü var.
    // PostgreSQL'de 'date' tipine eşlenir; saat dilimi (UTC/yerel) karmaşası yaşanmaz.
    public DateOnly Date { get; set; }

    public string Description { get; set; } = string.Empty;

    // Foreign Key: veritabanında gerçek bir sütun (transactions.category_id -> categories.id).
    public int CategoryId { get; set; }

    // Navigation property: ilişkili Category nesnesi. Veritabanında sütun DEĞİLDİR;
    // EF Core sorguda Include() ile istenirse doldurur, aksi halde null kalır.
    public Category? Category { get; set; }

    // Arayüzü denemek için üretilen örnek kayıtlar. Tek tuşla, gerçek kayıtlara dokunmadan silinebilsinler.
    public bool IsSample { get; set; }
}
