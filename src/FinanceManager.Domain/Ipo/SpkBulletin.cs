namespace FinanceManager.Domain.Ipo;

// İşlenmiş bir SPK haftalık bülteni. Aynı bülten iki kez indirilip taranmasın diye tutulur.
// Bültenin yalnızca "A. İzahname / ihraç belgesi onaylanan" bölümü okunur; kişi adları içeren
// yaptırım bölümleri ne okunur ne saklanır.
public class SpkBulletin
{
    public string No { get; set; } = string.Empty;     // "2026/87"
    public DateOnly Date { get; set; }
    public string Url { get; set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; set; }
    public bool HasShareIssues { get; set; }            // A bölümünde pay ihracı var mı
}
