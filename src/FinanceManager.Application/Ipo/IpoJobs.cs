using FinanceManager.Application.Market;

namespace FinanceManager.Application.Ipo;

// SPK halka arz takibi. Hangfire çağırır; sınıf Hangfire'ı bilmez.
public class IpoJobs(DataSourceMonitor monitor, IpoService ipo)
{
    public Task<int> SyncAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.Ipo, ipo.SyncAsync, cancellationToken);
}
