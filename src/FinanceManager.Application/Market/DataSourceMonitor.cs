using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.Market;

// Veri kaynaklarının kimlikleri (DataSourceRun.Source alanında saklanır).
public static class DataSources
{
    public const string PriceHistory = "price-history";
    public const string Tcmb = "tcmb";
    public const string Kap = "kap";
    public const string News = "news";
    public const string Ipo = "ipo";
}

// Her veri çekme işini kaydeder (ne zaman başladı, bitti mi, kaç kayıt geldi, hata var mı)
// ve kaynakların ne kadar taze olduğunu söyler.
public class DataSourceMonitor(IDataSourceRunRepository runs, TimeProvider time, ILogger<DataSourceMonitor> logger)
{
    // Kaynak tanımları: başlık, açıklama ve "bu kadar süre başarılı çekim yoksa bayat say" eşiği.
    private static readonly (string Source, string Title, string Description, TimeSpan StaleAfter)[] Definitions =
    [
        (DataSources.PriceHistory, "Fiyat geçmişi", "Takip listesindeki araçların günlük kapanışları (Yahoo Finance)", TimeSpan.FromHours(26)),
        // TCMB hafta sonu ve resmî tatillerde bülten yayımlamaz; 4 gün tolerans.
        (DataSources.Tcmb, "TCMB gösterge kurları", "Merkez Bankası'nın her iş günü ~15:30'da yayımladığı kurlar", TimeSpan.FromDays(4)),
        (DataSources.Kap, "KAP bildirimleri", "Kamuyu Aydınlatma Platformu'ndaki şirket açıklamaları", TimeSpan.FromHours(2)),
        (DataSources.Ipo, "SPK halka arz", "SPK başvuru listesi ve haftalık bültenlerdeki onaylar", TimeSpan.FromDays(3)),
        (DataSources.News, "Haber akışları", "Dünyadan teknoloji ve ekonomi (çevrilir), spor, fırsatlar ve Türkiye ekonomisi RSS akışları", TimeSpan.FromHours(2)),
    ];

    public async Task<int> RunAsync(string source, Func<CancellationToken, Task<int>> work, CancellationToken cancellationToken = default)
    {
        var runId = await runs.StartAsync(source, time.GetUtcNow(), cancellationToken);
        try
        {
            var count = await work(cancellationToken);
            await runs.FinishAsync(runId, time.GetUtcNow(), true, count, null, cancellationToken);
            logger.LogInformation("Veri kaynağı {Source} güncellendi: {Count} kayıt", source, count);
            return count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Veri kaynağı {Source} güncellenemedi", source);
            // Hata kaydı, asıl işin iptal edilmiş olabilecek token'ından bağımsız yazılsın.
            await runs.FinishAsync(runId, time.GetUtcNow(), false, 0, Truncate(ex.Message), CancellationToken.None);
            throw;   // Hangfire işi başarısız sayıp daha sonra yeniden dener
        }
    }

    public async Task<IReadOnlyList<DataSourceStatus>> GetStatusesAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var result = new List<DataSourceStatus>();
        foreach (var (source, title, description, staleAfter) in Definitions)
        {
            var last = await runs.GetLastAsync(source, cancellationToken);
            var lastSuccess = await runs.GetLastSuccessAsync(source, cancellationToken);
            result.Add(new DataSourceStatus(
                source, title, description,
                LastSuccessAt: lastSuccess?.FinishedAt,
                LastRunAt: last?.StartedAt,
                LastRunSucceeded: last?.Succeeded ?? false,
                LastError: last is { Succeeded: false } ? last.Error : null,
                LastItemCount: lastSuccess?.ItemCount ?? 0,
                IsStale: lastSuccess?.FinishedAt is not { } finished || now - finished > staleAfter));
        }
        return result;
    }

    private static string Truncate(string message) => message.Length <= 500 ? message : message[..500];
}
