using FinanceManager.Domain.PersonalFinance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> entity)
    {
        // Para için kesinlik: toplam 18 hane, virgülden sonra 2 -> PostgreSQL'de numeric(18,2).
        entity.Property(t => t.Amount).HasPrecision(18, 2);

        entity.Property(t => t.Description).HasMaxLength(200).IsRequired();

        // Tarihe göre sıralama/filtreleme çok yapılacak (aylık özet) -> index.
        entity.HasIndex(t => t.Date);

        // 1-N ilişki: bir Category'nin çok Transaction'ı olur, her Transaction'ın bir Category'si.
        entity.HasOne(t => t.Category)
              .WithMany(c => c.Transactions)
              .HasForeignKey(t => t.CategoryId)
              // İşlemi olan bir kategori silinemesin (Cascade olsaydı işlemler de silinirdi!).
              .OnDelete(DeleteBehavior.Restrict);
    }
}
