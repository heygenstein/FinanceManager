using SabahBulteni.Application.Market;
using SabahBulteni.Application.Newspaper;

namespace SabahBulteni.Application.News;

// KAP ve haber çekme işleri. Hangfire çağırır; sınıf Hangfire'ı bilmez.
public class NewsJobs(DataSourceMonitor monitor, DisclosureService disclosures, NewsService news, INewspaperBuilder paper, ArticleReader reader)
{
    public Task<int> SyncDisclosuresAsync(CancellationToken cancellationToken)
        => monitor.RunAsync(DataSources.Kap, disclosures.SyncAsync, cancellationToken);

    // Haberleri çeker ve çevirir; ardından gazetenin öne çıkan haberlerini önceden okur (tıklayınca beklemeden açılsın).
    public async Task<int> SyncNewsAsync(CancellationToken cancellationToken)
    {
        var added = await monitor.RunAsync(DataSources.News, news.SyncAsync, cancellationToken);
        await reader.PrepareAsync(await paper.BuildAsync(cancellationToken), cancellationToken);
        return added;
    }
}
