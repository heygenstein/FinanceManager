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
}

// Gazetenin bölümleri. Veritabanında int; değerler sabit.
public enum NewsSection
{
    Economy = 0,   // mevcut kayıtlar ekonomi akışlarından geldiği için varsayılan 0
    Agenda = 1,    // gündem
    Sports = 2,
    Magazine = 3
}
