using FinanceManager.Application.Market;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.News;

public class DisclosureService(
    IDisclosureSource source,
    IDisclosureRepository repository,
    IInstrumentRepository instruments,
    TimeProvider time)
{
    // İlk kurulumda ya da uzun kapalı kalmadan sonra en fazla bu kadar gün geriye gidilir.
    public const int MaxDaysBack = 7;

    // Son kayıtlı bildirimin gününden bugüne kadar her gün (bugün dahil) yeniden sorgulanır.
    // Son günü tekrar sormak gerekir: o gün yayımlanan yeni bildirimler olabilir; mükerrerler Id ile elenir.
    public static IReadOnlyList<DateOnly> DatesToFetch(DateOnly? lastStored, DateOnly today)
    {
        var earliest = today.AddDays(-MaxDaysBack);
        var start = lastStored is { } last && last > earliest ? last : earliest;
        var dates = new List<DateOnly>();
        for (var d = start; d <= today; d = d.AddDays(1)) dates.Add(d);
        return dates;
    }

    public async Task<int> SyncAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var latest = await repository.GetLatestPublishedAtAsync(cancellationToken);
        DateOnly? lastDay = latest is { } l ? DateOnly.FromDateTime(l.ToOffset(IstanbulOffset).DateTime) : null;

        var added = 0;
        foreach (var date in DatesToFetch(lastDay, today))
        {
            var disclosures = await source.GetByDateAsync(date, cancellationToken);
            added += await repository.AddNewAsync(disclosures, cancellationToken);
        }
        return added;
    }

    public async Task<IReadOnlyList<DisclosureView>> GetAsync(DisclosureScope scope, int days, CancellationToken cancellationToken = default)
    {
        var since = time.GetUtcNow().AddDays(-Math.Clamp(days, 1, MaxDaysBack));
        var watchCodes = await WatchlistCodesAsync(cancellationToken);

        // Takip listesindekiler gürültü dahil hep gösterilsin (ör. o şirketin pay geri alımı); diğerleri kapsama göre.
        var all = await repository.GetSinceAsync(since, DisclosureImportance.Noise, cancellationToken);

        return all
            .Select(d => (Disclosure: d, Watched: d.Codes.Any(watchCodes.Contains)))
            .Where(x => scope switch
            {
                DisclosureScope.Watchlist => x.Watched,
                DisclosureScope.Important => x.Watched || x.Disclosure.Importance == DisclosureImportance.Important,
                _ => true
            })
            .OrderByDescending(x => x.Disclosure.PublishedAt)
            .Take(300)
            .Select(x => new DisclosureView(
                x.Disclosure.Id, x.Disclosure.PublishedAt, x.Disclosure.Company, x.Disclosure.Codes.ToList(),
                x.Disclosure.Subject, x.Disclosure.Summary, x.Disclosure.Importance, x.Disclosure.Url, x.Watched))
            .ToList();
    }

    // "THYAO.IS" -> "THYAO": KAP kodlarıyla eşleşecek biçim.
    private async Task<HashSet<string>> WatchlistCodesAsync(CancellationToken cancellationToken)
    {
        var watchlist = await instruments.GetWatchlistAsync(cancellationToken);
        return watchlist
            .Select(w => w.Instrument!.Symbol)
            .Where(s => s.EndsWith(".IS", StringComparison.OrdinalIgnoreCase))
            .Select(s => s[..^3].ToUpperInvariant())
            .ToHashSet();
    }

    // Türkiye 2016'dan beri yıl boyu UTC+3.
    public static readonly TimeSpan IstanbulOffset = TimeSpan.FromHours(3);
}
