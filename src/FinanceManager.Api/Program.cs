using System.Globalization;
using System.Text.Json.Serialization;
using FinanceManager.Api;
using FinanceManager.Api.Endpoints;
using FinanceManager.Api.Jobs;
using FinanceManager.Application;
using FinanceManager.Infrastructure;
using Hangfire;
using Hangfire.PostgreSql;
using Serilog;

// Uygulama ayağa kalkmadan önce oluşan hataları da yakalayabilmek için geçici (bootstrap) logger.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    var turkish = new CultureInfo("tr-TR");
    CultureInfo.DefaultThreadCurrentCulture = turkish;
    CultureInfo.DefaultThreadCurrentUICulture = turkish;

    // Serilog: konsola ve günlük dönen log dosyalarına (logs/financemanager-YYYYMMDD.log) yazar.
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

    // Hangfire: zamanlanmış/arka plan işleri. İş kuyruğu ve geçmişi aynı PostgreSQL'de, "hangfire" şemasında tutulur;
    // uygulama kapanıp açılsa da işler kaybolmaz. Panel: http://localhost:5104/hangfire (yalnızca bu bilgisayardan).
    builder.Services.AddHangfire(config => config
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(builder.Configuration.GetConnectionString("FinanceDb"))));
    builder.Services.AddHangfireServer(options => options.WorkerCount = 2);
    // Başarısız iş en fazla 3 kez (artan aralıklarla) yeniden denensin.
    GlobalJobFilters.Filters.Add(new AutomaticRetryAttribute { Attempts = 3 });

    // Enum'lar JSON'da sayı değil metin olarak gitsin: "Expense" (TypeScript tarafında okunaklı).
    builder.Services.ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    // Hatalar standart "ProblemDetails" (RFC 9457) biçiminde döner.
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<BusinessRuleExceptionHandler>();
    builder.Services.AddOpenApi();

    var app = builder.Build();

    // Bekleyen migration'ları uygula: uygulama her açılışta veritabanını güncel şemaya getirir.
    await app.Services.ApplyMigrationsAsync();
    app.Services.ScheduleMarketJobs();

    // Sıra önemli: istek logu en dışta olmalı ki hata işlendikten SONRAKİ gerçek durum kodunu (400/500) görsün.
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
        app.MapOpenApi();   // API tanımı: /openapi/v1.json

    var api = app.MapGroup("/api");
    api.MapPersonalFinanceEndpoints();
    api.MapMarketEndpoints();
    api.MapNewsEndpoints();
    api.MapIpoEndpoints();
    api.MapAlertEndpoints();
    api.MapNewsletterEndpoints();
    api.MapNewspaperEndpoints();

    app.MapHangfireDashboard("/hangfire", new DashboardOptions { DashboardTitle = "FinanceManager · İşler" });

    // React uygulamasının derlenmiş hali (npm run build -> wwwroot) buradan sunulur.
    // /api ile başlamayan her adres index.html'e düşer; sayfa yönlendirmesini React Router yapar.
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.MapFallbackToFile("index.html");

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
