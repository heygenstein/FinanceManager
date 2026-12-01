namespace FinanceManager.Application.Market;

// Zamanlanmış işler. Hangfire bu metotları çağırır ama bu sınıf Hangfire'ı bilmez:
// aynı işleri bir test, bir buton ya da başka bir zamanlayıcı da çalıştırabilir.
public class MarketJobs(DataSourceMonitor monitor, PriceHistoryService history, TcmbRatesService tcmb)
{
    public Task<int> SyncPriceHistoryAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.PriceHistory, history.SyncWatchlistAsync, cancellationToken);

    public Task<int> SyncTcmbRatesAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.Tcmb, tcmb.SyncAsync, cancellationToken);
}
