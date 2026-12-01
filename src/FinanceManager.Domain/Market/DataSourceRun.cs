namespace FinanceManager.Domain.Market;

// Bir veri kaynağından yapılan her çekimin kaydı. "Veri ne kadar taze?" sorusunun cevabı buradan gelir:
// scraper/istemci sessizce bozulursa, son başarılı çekim zamanı eskir ve arayüzde uyarı çıkar.
public class DataSourceRun
{
    public long Id { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public bool Succeeded { get; set; }
    public int ItemCount { get; set; }
    public string? Error { get; set; }
}
