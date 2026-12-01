using FinanceManager.Domain.Market;

namespace FinanceManager.Application.Market;

// Piyasa verisi kaynağı. Bugün Yahoo Finance; yarın başka (ücretsiz ya da lisanslı) bir kaynak
// takılabilir. Application ve arayüz bu değişiklikten etkilenmez.
public interface IMarketDataProvider
{
    // Ön sayfadaki sabit göstergeler. Bir gösterge alınamazsa listeden düşer; diğerleri yine döner.
    Task<IReadOnlyList<MarketQuote>> GetOverviewQuotesAsync(CancellationToken cancellationToken = default);

    // Bir aracın anlık fiyatı ve gün içi seyri. Alınamazsa null.
    Task<MarketQuote?> GetQuoteAsync(string symbol, string name, MarketAssetClass assetClass, CancellationToken cancellationToken = default);

    // Günlük fiyat geçmişi. Sembol bulunamazsa null.
    Task<DailyHistory?> GetDailyHistoryAsync(string symbol, HistoryRange range, CancellationToken cancellationToken = default);

    // Sembol/isim araması (ör. "aselsan" -> ASELS.IS).
    Task<IReadOnlyList<InstrumentInfo>> SearchAsync(string query, CancellationToken cancellationToken = default);
}

// TCMB gösterge kurları kaynağı.
public interface ITcmbRatesSource
{
    // O güne ait bülten; tatil/hafta sonu ya da henüz yayımlanmadıysa null.
    Task<TcmbBulletin?> GetBulletinAsync(DateOnly date, CancellationToken cancellationToken = default);
}
