namespace FinanceManager.Domain.Market;

// TCMB'nin her iş günü ~15:30'da yayımladığı gösterge niteliğindeki döviz kuru. Anahtar: (Date, CurrencyCode).
// Bazı dövizlerde efektif (banknot) kur yayımlanmaz; o alanlar boş (null) kalır.
public class TcmbRate
{
    public DateOnly Date { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Unit { get; set; } = 1;   // ör. JPY 100 birim üzerinden yayımlanır
    public decimal? ForexBuying { get; set; }
    public decimal? ForexSelling { get; set; }
    public decimal? BanknoteBuying { get; set; }
    public decimal? BanknoteSelling { get; set; }
    public string BulletinNo { get; set; } = string.Empty;
}
