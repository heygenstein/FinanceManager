using FinanceManager.Application.Market;
using Hangfire;

namespace FinanceManager.Api.Jobs;

// Zamanlanmış işlerin takvimi. Saatler İstanbul saatine göredir (cron: dakika saat gün ay haftanın-günü).
public static class JobSchedule
{
    public static void ScheduleMarketJobs(this IServiceProvider services)
    {
        var recurring = services.GetRequiredService<IRecurringJobManager>();
        var background = services.GetRequiredService<IBackgroundJobClient>();
        var options = new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul") };

        // Seans boyunca yarım saatte bir (hafta içi 10:00-18:30): günün çubuğu güncel kalsın.
        recurring.AddOrUpdate<MarketJobs>("price-history-session",
            jobs => jobs.SyncPriceHistoryAsync(CancellationToken.None), "*/30 10-18 * * 1-5", options);

        // Her gün sabah ve akşam: kripto hafta sonu da işlem görür, ABD piyasaları akşam kapanır.
        recurring.AddOrUpdate<MarketJobs>("price-history-daily",
            jobs => jobs.SyncPriceHistoryAsync(CancellationToken.None), "0 8,20 * * *", options);

        // TCMB bülteni ~15:30'da yayımlanır; gecikmeye karşı 15:40, 16:40 ve 17:40'ta dene.
        recurring.AddOrUpdate<MarketJobs>("tcmb-rates",
            jobs => jobs.SyncTcmbRatesAsync(CancellationToken.None), "40 15-17 * * 1-5", options);

        // Açılışta bir kez: bilgisayar kapalıyken kaçırılan veriyi tamamla. İşler artımlı olduğu için
        // veri zaten günceldeyse birkaç saniyede biter.
        Enqueue(background, DataSources.PriceHistory);
        Enqueue(background, DataSources.Tcmb);
    }

    // "Şimdi güncelle" düğmesi de bunu kullanır. Bilinmeyen kaynak için false.
    public static bool Enqueue(IBackgroundJobClient background, string source)
    {
        switch (source)
        {
            case DataSources.PriceHistory:
                background.Enqueue<MarketJobs>(jobs => jobs.SyncPriceHistoryAsync(CancellationToken.None));
                return true;
            case DataSources.Tcmb:
                background.Enqueue<MarketJobs>(jobs => jobs.SyncTcmbRatesAsync(CancellationToken.None));
                return true;
            default:
                return false;
        }
    }
}
