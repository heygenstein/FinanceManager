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
        public DbSet<Category> Categories => Set<Category>();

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

                // 1-N ilişki: bir Category'nin çok Transaction'ı olur, her Transaction'ın bir Category'si.
                entity.HasOne(t => t.Category)
                      .WithMany(c => c.Transactions)
                      .HasForeignKey(t => t.CategoryId)
                      // İşlemi olan bir kategori silinemesin (Cascade olsaydı işlemler de silinirdi!).
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Category>(entity =>
            {
                entity.Property(c => c.Name).HasMaxLength(50).IsRequired();

                // Aynı isimde iki kategori olmasın: UNIQUE index.
                entity.HasIndex(c => c.Name).IsUnique();

                // Seed data: uygulama ilk kurulduğunda hazır gelen kategoriler.
                entity.HasData(
                    new Category { Id = 1, Name = "Maaş", Type = TransactionType.Income },
                    new Category { Id = 2, Name = "Diğer Gelir", Type = TransactionType.Income },
                    new Category { Id = 3, Name = "Market", Type = TransactionType.Expense },
                    new Category { Id = 4, Name = "Fatura", Type = TransactionType.Expense },
                    new Category { Id = 5, Name = "Kira", Type = TransactionType.Expense },
                    new Category { Id = 6, Name = "Ulaşım", Type = TransactionType.Expense },
                    new Category { Id = 7, Name = "Diğer Gider", Type = TransactionType.Expense }
                );
            });
        }
    }
}
