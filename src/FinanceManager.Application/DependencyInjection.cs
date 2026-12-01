using FinanceManager.Application.PersonalFinance;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceManager.Application;

// Her katman kendi servislerini kendisi kaydeder; Api projesi (Program.cs) sadece bunu çağırır.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<TransactionService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<OverviewService>();
        services.AddScoped<SampleDataService>();
        return services;
    }
}
