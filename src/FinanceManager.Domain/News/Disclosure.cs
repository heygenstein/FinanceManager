namespace FinanceManager.Domain.News;

// KAP (Kamuyu Aydınlatma Platformu) bildirimi. Id, KAP'ın kendi bildirim numarasıdır:
// https://www.kap.org.tr/tr/Bildirim/{Id}
public class Disclosure
{
    public long Id { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
    public string Company { get; set; } = string.Empty;

    // Virgülle ayrılmış hisse kodları: "GARAN, TGB". Borsa İstanbul duyurularında boş olabilir.
    public string StockCodes { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string DisclosureClass { get; set; } = string.Empty;   // ODA, DG, DKB, FR...
    public DisclosureImportance Importance { get; set; }

    public string Url => $"https://www.kap.org.tr/tr/Bildirim/{Id}";

    public IEnumerable<string> Codes => StockCodes
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

public enum DisclosureImportance
{
    Noise = 0,      // devre kesici, bilgi formu güncellemesi, varant... (varsayılan olarak gizlenir)
    Normal = 1,
    Important = 2   // özel durum açıklaması, yeni iş ilişkisi, kâr payı, sermaye artırımı...
}
