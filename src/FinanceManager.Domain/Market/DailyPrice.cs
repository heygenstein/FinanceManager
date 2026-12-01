namespace FinanceManager.Domain.Market;

// Bir aracın bir günlük fiyat özeti (OHLC + hacim). Anahtar: (InstrumentId, Date).
// Grafikler ve 52 haftalık en yüksek/en düşük değerler bu tablodan hesaplanır.
public class DailyPrice
{
    public int InstrumentId { get; set; }
    public Instrument? Instrument { get; set; }

    public DateOnly Date { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public long? Volume { get; set; }
}
