using FinanceManager.Application.Alerts;
using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.Newsletter;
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

        // KAP: 07:00-23:55 arası 5 dakikada bir (gece bildirim çok az, sabah ilk açılışta zaten tamamlanır).
        recurring.AddOrUpdate<NewsJobs>("kap-disclosures",
            jobs => jobs.SyncDisclosuresAsync(CancellationToken.None), "*/5 7-23 * * *", options);

        // Haber akışları: 15 dakikada bir.
        recurring.AddOrUpdate<NewsJobs>("news-feeds",
            jobs => jobs.SyncNewsAsync(CancellationToken.None), "*/15 * * * *", options);

        // SPK halka arz: hafta içi 09:00, 13:00 ve 18:30 (bültenler genelde akşam yayımlanır).
        recurring.AddOrUpdate<IpoJobs>("spk-ipo", jobs => jobs.SyncAsync(CancellationToken.None), "0 9,13 * * 1-5", options);
        recurring.AddOrUpdate<IpoJobs>("spk-ipo-evening", jobs => jobs.SyncAsync(CancellationToken.None), "30 18,21 * * 1-5", options);

        // Alarmlar: 5 dakikada bir değerlendirilir (fiyat önbelleği 60 sn olduğu için daha sık sorgu gereksiz).
        recurring.AddOrUpdate<AlertJobs>("alerts", jobs => jobs.EvaluateAsync(CancellationToken.None), "*/5 * * * *", options);

        // Sabah özeti: her gün 08:30.
        recurring.AddOrUpdate<AlertJobs>("morning-summary", jobs => jobs.SendMorningSummaryAsync(CancellationToken.None), "30 8 * * *", options);

        // Arkadaşlara giden e-posta bülteni: her gün 08:30.
        recurring.AddOrUpdate<NewsletterJobs>("newsletter", jobs => jobs.SendDailyAsync(CancellationToken.None), "30 8 * * *", options);

        // Açılışta bir kez: bilgisayar kapalıyken kaçırılan veriyi tamamla. İşler artımlı olduğu için
        // veri zaten günceldeyse birkaç saniyede biter.
        Enqueue(background, DataSources.PriceHistory);
        Enqueue(background, DataSources.Tcmb);
        Enqueue(background, DataSources.Kap);
        Enqueue(background, DataSources.News);
        Enqueue(background, DataSources.Ipo);

        // 08:30'dan sonra açıldıysa günün özeti (henüz gönderilmediyse) yine gelsin.
        // Önce veriler tazelensin diye 2 dakika sonra çalışır.
        background.Schedule<AlertJobs>(jobs => jobs.SendMorningSummaryIfDueAsync(CancellationToken.None), TimeSpan.FromMinutes(2));
        // Bülten de: 08:30-12:00 arası açıldıysa ve bugün gönderilmediyse (veriler tazelensin diye 3 dk sonra).
        background.Schedule<NewsletterJobs>(jobs => jobs.SendIfDueAsync(CancellationToken.None), TimeSpan.FromMinutes(3));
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
            case DataSources.Kap:
                background.Enqueue<NewsJobs>(jobs => jobs.SyncDisclosuresAsync(CancellationToken.None));
                return true;
            case DataSources.News:
                background.Enqueue<NewsJobs>(jobs => jobs.SyncNewsAsync(CancellationToken.None));
                return true;
            case DataSources.Ipo:
                background.Enqueue<IpoJobs>(jobs => jobs.SyncAsync(CancellationToken.None));
                return true;
            default:
                return false;
        }
    }
}
