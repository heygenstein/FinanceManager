using FinanceManager.Domain.Market;

namespace FinanceManager.Application.Market;

// Bir aracın anlık (veya gecikmeli) fiyatı. Projenin temel kuralı: her veri kaynağını ve zamanını taşır.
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
