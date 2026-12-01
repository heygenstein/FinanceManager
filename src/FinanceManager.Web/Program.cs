using System.Globalization;
using FinanceManager.Application;
using FinanceManager.Infrastructure;
using FinanceManager.Web.Components;
using MudBlazor.Services;
using Serilog;

// Uygulama ayağa kalkmadan önce oluşan hataları da yakalayabilmek için geçici (bootstrap) logger.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Sayı, para ve tarih biçimleri her yerde Türkçe olsun (1.234,56 ₺ / 02.12.2026).
    var turkish = new CultureInfo("tr-TR");
    CultureInfo.DefaultThreadCurrentCulture = turkish;
    CultureInfo.DefaultThreadCurrentUICulture = turkish;

    // Serilog: konsola ve günlük dönen log dosyalarına (logs/financemanager-YYYYMMDD.log) yazar.
    // Seviyeler appsettings.json'daki "Serilog" bölümünden okunur.
    builder.Services.AddSerilog((services, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            Path.Combine(builder.Environment.ContentRootPath, "logs", "financemanager-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 14));

    // Katmanlar kendi servislerini kaydeder (Composition Root burası).
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddMudServices();
    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    var app = builder.Build();

    // Bekleyen migration'ları uygula: uygulama her açılışta veritabanını güncel şemaya getirir.
    await app.Services.ApplyMigrationsAsync();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
    }

    app.UseRequestLocalization("tr-TR");
    app.UseSerilogRequestLogging();
    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)   // EF araçlarının (dotnet ef) normal kapanışını hata sayma
{
    Log.Fatal(ex, "Uygulama başlatılamadı");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
