namespace FinanceManager.Application.Market;

// Piyasa verisi kaynağı. Bugün Yahoo Finance; yarın başka (ücretsiz ya da lisanslı) bir kaynak
// takılabilir. Application ve arayüz bu değişiklikten etkilenmez.
public interface IMarketDataProvider
{
    // Bir gösterge alınamazsa listeden düşer; diğerleri yine döner (kısmi başarı).
    Task<IReadOnlyList<MarketQuote>> GetOverviewQuotesAsync(CancellationToken cancellationToken = default);
}
