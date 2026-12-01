namespace FinanceManager.Domain.Market;

// Kullanıcının takip listesindeki bir satır.
public class WatchlistItem
{
    public int Id { get; set; }
    public int InstrumentId { get; set; }
    public Instrument? Instrument { get; set; }
    public DateTimeOffset AddedAt { get; set; }
    public int SortOrder { get; set; }
}
