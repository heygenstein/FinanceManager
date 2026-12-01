using FinanceManager.Application.Market;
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

        return services;
    }
}
