namespace FinanceManager.Domain.Market;

// Takip edilen bir piyasa aracı: hisse, endeks, döviz, emtia, kripto...
// Symbol, veri kaynağındaki kimliğidir (Yahoo: "THYAO.IS", "BTC-USD", "USDTRY=X").
public class Instrument
{
    public int Id { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public MarketAssetClass AssetClass { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Exchange { get; set; } = string.Empty;

    public List<DailyPrice> Prices { get; set; } = new();

    // Borsa İstanbul ve vadeli kontratlar ~15 dk gecikmeli gelir.
    public bool IsDelayed => Symbol.EndsWith(".IS", StringComparison.OrdinalIgnoreCase)
                             || Symbol.EndsWith("=F", StringComparison.OrdinalIgnoreCase);
}
