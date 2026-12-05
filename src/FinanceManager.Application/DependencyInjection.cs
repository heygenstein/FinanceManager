using FinanceManager.Application.Alerts;
using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Application.Newsletter;
using FinanceManager.Application.PersonalFinance;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Application;

// Her katman kendi servislerini kendisi kaydeder; Api projesi (Program.cs) sadece bunu çağırır.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        // Kişisel finans
        services.AddScoped<TransactionService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<OverviewService>();
        services.AddScoped<SampleDataService>();

        // Piyasa
        services.AddScoped<DataSourceMonitor>();
        services.AddScoped<PriceHistoryService>();
        services.AddScoped<WatchlistService>();
        services.AddScoped<TcmbRatesService>();
        services.AddScoped<MarketJobs>();

        // KAP ve haberler
        services.AddScoped<DisclosureService>();
        services.AddScoped<NewsService>();
        services.AddScoped<NewsJobs>();

        // Halka arz
        services.AddScoped<IpoService>();
        services.AddScoped<IpoJobs>();

        // Alarmlar ve bildirimler
        services.AddScoped<NotificationDispatcher>();
        services.AddScoped<AlertService>();
        services.AddScoped<MorningSummaryService>();
        services.AddScoped<AlertJobs>();

        // Arkadaşlara giden e-posta bülteni
        services.AddScoped<IBulletinComposer, BulletinComposer>();
        services.AddScoped<FinanceManager.Application.Newspaper.INewspaperBuilder, FinanceManager.Application.Newspaper.NewspaperService>();
        services.AddScoped<FinanceManager.Application.Newspaper.ArticleReader>();
        services.AddScoped<NewsletterService>();
        services.AddScoped<NewsletterJobs>();

        return services;
    }
}
