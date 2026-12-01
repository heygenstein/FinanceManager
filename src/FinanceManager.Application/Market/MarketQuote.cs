namespace FinanceManager.Application.Market;

// Panelin üst şeridindeki tek bir piyasa göstergesi (BIST 100, Dolar, Gram Altın...).
// Projenin temel kuralı: her veri kaynağını ve zamanını taşır.
public record MarketQuote(
    string Symbol,
    string Name,
    MarketAssetClass AssetClass,
    decimal Price,
    decimal PreviousClose,
    string Currency,
    DateTimeOffset AsOf,
    string Source,
    bool IsDelayed,
    IReadOnlyList<decimal> Sparkline)   // gün içi fiyat noktaları (mini grafik için)
{
    public decimal Change => Price - PreviousClose;
    public decimal ChangePercent => PreviousClose == 0 ? 0 : Math.Round(Change / PreviousClose * 100, 2);
}

public enum MarketAssetClass
{
    Index = 0,
    Currency = 1,
    Commodity = 2,
    Crypto = 3
}
