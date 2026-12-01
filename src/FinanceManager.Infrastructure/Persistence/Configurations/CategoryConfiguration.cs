using FinanceManager.Domain.PersonalFinance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> entity)
    {
        entity.Property(c => c.Name).HasMaxLength(50).IsRequired();

        // Aynı isimde iki kategori olmasın: UNIQUE index.
        entity.HasIndex(c => c.Name).IsUnique();

        // PostgreSQL'de Id'yi bir sayaç (identity) üretir. Aşağıdaki seed kayıtlarına Id'leri biz
        // elle verdiğimiz için sayaç ilerlemez; ileride eklenecek ilk kategori Id=1 almaya çalışıp
        // çakışırdı. Sayacı 1000'den başlatarak seed'e 1-999 arasını ayırıyoruz.
        entity.Property(c => c.Id).HasIdentityOptions(startValue: 1000);

        // Seed data: veritabanı ilk oluşturulduğunda hazır gelen kategoriler.
        entity.HasData(
            new Category { Id = 1, Name = "Maaş", Type = TransactionType.Income },
            new Category { Id = 2, Name = "Diğer Gelir", Type = TransactionType.Income },
            new Category { Id = 3, Name = "Market", Type = TransactionType.Expense },
            new Category { Id = 4, Name = "Fatura", Type = TransactionType.Expense },
            new Category { Id = 5, Name = "Kira", Type = TransactionType.Expense },
            new Category { Id = 6, Name = "Ulaşım", Type = TransactionType.Expense },
            new Category { Id = 7, Name = "Diğer Gider", Type = TransactionType.Expense }
        );
    }
}
