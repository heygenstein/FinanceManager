using SabahBulteni.Application.Market;

namespace SabahBulteni.Application.Ipo;

// SPK halka arz takibi. Hangfire çağırır; sınıf Hangfire'ı bilmez.
public class IpoJobs(DataSourceMonitor monitor, IpoService ipo)
{
    public Task<int> SyncAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.Ipo, ipo.SyncAsync, cancellationToken);
}
