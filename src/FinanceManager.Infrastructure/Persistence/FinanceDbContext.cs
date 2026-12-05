using FinanceManager.Domain.Alerts;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.Market;
using FinanceManager.Domain.News;
using FinanceManager.Domain.Newsletter;
using FinanceManager.Domain.PersonalFinance;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.Persistence;

// DbContext: uygulama ile veritabanı arasındaki köprü.
// - Bağlantıyı yönetir
// - LINQ sorgularını SQL'e çevirir
// - Nesnelerdeki değişiklikleri izler (tracking) ve SaveChanges() ile veritabanına yazar
//
// Bağlantı bilgisi artık burada değil: DI, ayarlardan (appsettings / user-secrets) okuyup
// "options" olarak veriyor. Bkz. DependencyInjection.cs
public class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();

    // Piyasa
    public DbSet<Instrument> Instruments => Set<Instrument>();
    public DbSet<DailyPrice> DailyPrices => Set<DailyPrice>();
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();
    public DbSet<TcmbRate> TcmbRates => Set<TcmbRate>();
    public DbSet<DataSourceRun> DataSourceRuns => Set<DataSourceRun>();

    // KAP ve haberler
    public DbSet<Disclosure> Disclosures => Set<Disclosure>();
    public DbSet<NewsArticle> NewsArticles => Set<NewsArticle>();

    // Halka arz
    public DbSet<IpoApplication> IpoApplications => Set<IpoApplication>();
    public DbSet<SpkBulletin> SpkBulletins => Set<SpkBulletin>();

    // Alarmlar
    public DbSet<AlertRule> AlertRules => Set<AlertRule>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // E-posta bülteni
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<NewsletterIssue> NewsletterIssues => Set<NewsletterIssue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configurations klasöründeki tüm IEntityTypeConfiguration sınıflarını bulup uygular.
        // Böylece her tablonun ayarı kendi dosyasında durur; bu sınıf modüller eklendikçe şişmez.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinanceDbContext).Assembly);
    }
}
