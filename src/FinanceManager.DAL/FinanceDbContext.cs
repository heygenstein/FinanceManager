using FinanceManager.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.DAL
{
    // DbContext: uygulama ile veritabanı arasındaki köprü.
    // - Bağlantıyı yönetir
    // - LINQ sorgularını SQL'e çevirir
    // - Nesnelerdeki değişiklikleri izler (tracking) ve SaveChanges() ile veritabanına yazar
    public class FinanceDbContext : DbContext
    {
        // Geçici: Faz 8'de bu bilgi appsettings.json / Registry'ye taşınacak.
        private const string ConnectionString =
            @"Server=.\SQLEXPRESS;Database=FinanceManagerDb;Trusted_Connection=True;TrustServerCertificate=True";

        // Her DbSet veritabanında bir tabloya karşılık gelir: Transactions tablosu.
        public DbSet<Transaction> Transactions => Set<Transaction>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(ConnectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Transaction>(entity =>
            {
                // Para için SQL tarafında da kesinlik belirtiyoruz: toplam 18 hane, virgülden sonra 2.
                // Belirtilmezse EF Core uyarı verir ve veri kırpılabilir.
                entity.Property(t => t.Amount).HasPrecision(18, 2);

                entity.Property(t => t.Description).HasMaxLength(200).IsRequired();
            });
        }
    }
}
