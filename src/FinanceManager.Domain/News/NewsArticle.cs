namespace FinanceManager.Domain.News;

// RSS'ten gelen bir haber. Telif nedeniyle haberin tam metni saklanmaz:
// başlık, kaynağın akışta verdiği kısa özet, fotoğraf adresi (kaynağından gösterilir) ve habere giden bağlantı.
public class NewsArticle
{
    public long Id { get; set; }
    public string Source { get; set; } = string.Empty;
    public NewsSection Section { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? ImageUrl { get; set; }
    public string Url { get; set; } = string.Empty;
    public DateTimeOffset PublishedAt { get; set; }

    // Yabancı haberler Türkçeye çevrilir (yerel çeviri sunucusu). Çeviri bekleyen haberde Title hâlâ özgün dildedir.
    public string Language { get; set; } = "tr";
    public string? OriginalTitle { get; set; }
    public bool NeedsTranslation { get; set; }
}

// Haber bölümleri. Veritabanında int; değerler sabit (eski kayıtlar silinene kadar 1 ve 3 de durur).
public enum NewsSection
{
    Economy = 0,        // Türkiye ekonomisi: KAP ve Haberler sayfasındaki haber bandı
    Agenda = 1,         // artık okunmuyor
    Sports = 2,
    Magazine = 3,       // artık okunmuyor
    Technology = 4,     // dünyadan teknoloji (çevrilir)
    WorldEconomy = 5,   // dünya ekonomisi (çevrilir)
    Deals = 6           // teknolojik ürün fırsatları
}
