namespace FinanceManager.Domain.Market;

// Veritabanında int olarak saklanır; değerleri sabit tutuyoruz.
public enum MarketAssetClass
{
    Index = 0,
    Currency = 1,
    Commodity = 2,
    Crypto = 3,
    Equity = 4,   // hisse senedi
    Fund = 5      // borsa yatırım fonu / yatırım fonu
}
