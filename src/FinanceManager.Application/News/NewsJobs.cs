using FinanceManager.Application.Market;

namespace FinanceManager.Application.News;

// KAP ve haber çekme işleri. Hangfire çağırır; sınıf Hangfire'ı bilmez.
public class NewsJobs(DataSourceMonitor monitor, DisclosureService disclosures, NewsService news)
{
    public Task<int> SyncDisclosuresAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.Kap, disclosures.SyncAsync, cancellationToken);

    public Task<int> SyncNewsAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.News, news.SyncAsync, cancellationToken);
}
