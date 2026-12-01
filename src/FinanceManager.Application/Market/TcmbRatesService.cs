namespace FinanceManager.Application.Market;

public record TcmbRateView(
    string CurrencyCode, string Name, int Unit,
    decimal? ForexBuying, decimal? ForexSelling, decimal? BanknoteBuying, decimal? BanknoteSelling,
    decimal? ChangePercent);   // döviz satış kurunun bir önceki bültene göre değişimi

public record TcmbView(DateOnly Date, string BulletinNo, DateOnly? PreviousDate, IReadOnlyList<TcmbRateView> Rates);

public class TcmbRatesService(ITcmbRatesSource source, ITcmbRateRepository repository, TimeProvider time)
{
    // En fazla bu kadar gün geriye gidilir (ilk kurulumda ve uzun kapalı kalmalarda).
    public const int MaxDaysBack = 10;

    // Hangi günlerin bültenleri çekilmeli? Son kayıtlı günden sonraki hafta içi günler.
    // Resmî tatiller burada bilinmez; o günler için kaynak "bülten yok" (null) döner ve atlanır.
    public static IReadOnlyList<DateOnly> DatesToFetch(DateOnly? lastStored, DateOnly today)
    {
        var earliest = today.AddDays(-MaxDaysBack);
        var start = lastStored is { } last && last.AddDays(1) > earliest ? last.AddDays(1) : earliest;

        var dates = new List<DateOnly>();
        for (var d = start; d <= today; d = d.AddDays(1))
            if (d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                dates.Add(d);
        return dates;
    }

    public async Task<int> SyncAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var last = await repository.GetLastDateAsync(cancellationToken);
        var count = 0;

        foreach (var date in DatesToFetch(last, today))
        {
            var bulletin = await source.GetBulletinAsync(date, cancellationToken);
            if (bulletin is not null)
                count += await repository.UpsertAsync(bulletin, cancellationToken);
        }
        return count;
    }

    public async Task<TcmbView?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        var latest = await repository.GetLatestAsync(cancellationToken);
        if (latest is null) return null;
        var previous = await repository.GetLatestBeforeAsync(latest.Date, cancellationToken);

        var rates = latest.Rates.Select(r =>
        {
            var before = previous?.Rates.FirstOrDefault(p => p.CurrencyCode == r.CurrencyCode)?.ForexSelling;
            decimal? change = before is > 0 && r.ForexSelling is { } now
                ? Math.Round((now - before.Value) / before.Value * 100, 2)
                : null;
            return new TcmbRateView(r.CurrencyCode, r.Name, r.Unit, r.ForexBuying, r.ForexSelling, r.BanknoteBuying, r.BanknoteSelling, change);
        }).ToList();

        return new TcmbView(latest.Date, latest.BulletinNo, previous?.Date, rates);
    }
}
