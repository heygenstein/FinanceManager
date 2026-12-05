using FinanceManager.Application.Alerts;
using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.Newsletter;
using FinanceManager.Application.PersonalFinance;
using FinanceManager.Infrastructure.Alerts;
using FinanceManager.Infrastructure.Ipo;
using FinanceManager.Infrastructure.Market;
using FinanceManager.Infrastructure.News;
using FinanceManager.Infrastructure.Newsletter;
using FinanceManager.Infrastructure.PersonalFinance;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Bağlantı dizesi koddan çıktı: appsettings.json + user-secrets (şifre) birleşiminden gelir.
        var connectionString = configuration.GetConnectionString("FinanceDb")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:FinanceDb ayarı bulunamadı. README içindeki kurulum adımlarına bakın.");

        services.AddDbContextFactory<FinanceDbContext>(options => options
            .UseNpgsql(connectionString)
            // PostgreSQL geleneği: tablo/sütun adları küçük harf ve alt çizgili (category_id).
            .UseSnakeCaseNamingConvention());

        // Arayüz -> somut sınıf eşlemesi. Application sadece arayüzü bilir.
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();

        // Piyasa verisi
        services.AddMemoryCache();
        services.AddHttpClient<YahooFinanceClient>(http =>
        {
            http.BaseAddress = new Uri("https://query1.finance.yahoo.com/");
            http.Timeout = TimeSpan.FromSeconds(10);
            // Yahoo, tarayıcı gibi görünmeyen istekleri reddedebiliyor.
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        });
        services.AddScoped<IMarketDataProvider, YahooMarketDataProvider>();

        services.AddHttpClient<ITcmbRatesSource, TcmbRatesClient>(http =>
        {
            http.BaseAddress = new Uri("https://www.tcmb.gov.tr/kurlar/");
            http.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddScoped<IInstrumentRepository, InstrumentRepository>();
        services.AddScoped<IPriceHistoryRepository, PriceHistoryRepository>();
        services.AddScoped<ITcmbRateRepository, TcmbRateRepository>();
        services.AddScoped<IDataSourceRunRepository, DataSourceRunRepository>();

        // KAP ve haberler
        services.AddHttpClient<IDisclosureSource, KapClient>(http =>
        {
            http.BaseAddress = new Uri("https://www.kap.org.tr/");
            http.Timeout = TimeSpan.FromSeconds(30);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        });
        services.AddHttpClient<INewsFeedSource, RssClient>(http =>
        {
            http.Timeout = TimeSpan.FromSeconds(15);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            // Bazı siteler (The Guardian) Accept başlığı olmayan isteği reddeder.
            http.DefaultRequestHeaders.Accept.ParseAdd("application/rss+xml, application/atom+xml, application/xml;q=0.9, text/xml;q=0.9, */*;q=0.8");
        });
        // Haberin tamamı (gazetedeki okuma paneli) ve fotoğrafsız haberlerin kapak fotoğrafı.
        services.AddHttpClient<IArticleFetcher, ArticleFetcher>(http =>
        {
            http.Timeout = TimeSpan.FromSeconds(15);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
            http.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.8");
            http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9,tr;q=0.8");
        });
        services.AddScoped<IDisclosureRepository, DisclosureRepository>();
        services.AddScoped<INewsRepository, NewsRepository>();

        // Yerel çeviri sunucusu (tools/translator). İlk istekte model yüklenir; 120 haber ~10-20 sn.
        services.AddHttpClient<ITranslator, LocalTranslator>(http =>
        {
            http.BaseAddress = new Uri(configuration["Translator:Url"] ?? "http://127.0.0.1:5057/");
            http.Timeout = TimeSpan.FromMinutes(2);
        });

        // Halka arz (SPK)
        services.AddHttpClient<ISpkSource, SpkClient>(http =>
        {
            http.BaseAddress = new Uri("https://spk.gov.tr/");
            http.Timeout = TimeSpan.FromSeconds(60);   // bülten PDF'leri birkaç MB olabilir
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        });
        services.AddScoped<IIpoRepository, IpoRepository>();

        // Alarmlar ve Telegram
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddHttpClient<INotificationChannel, TelegramChannel>(http =>
            {
                http.BaseAddress = new Uri("https://api.telegram.org/");
                http.Timeout = TimeSpan.FromSeconds(15);
            })
            // ÖNEMLİ: bot anahtarı istek adresinde. Varsayılan HttpClient logları adresi yazar;
            // anahtar log dosyalarına düşmesin diye bu istemcinin tüm logları kapalı.
            .RemoveAllLoggers();

        // E-posta bülteni (Gmail SMTP; ayarlar user-secrets'ta)
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<INewsletterRepository, NewsletterRepository>();

        return services;
    }

    // Uygulama açılırken bekleyen migration'ları uygular (tablo yoksa oluşturur, şema eskiyse günceller).
    public static async Task ApplyMigrationsAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var dbFactory = services.GetRequiredService<IDbContextFactory<FinanceDbContext>>();
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
    }
}
