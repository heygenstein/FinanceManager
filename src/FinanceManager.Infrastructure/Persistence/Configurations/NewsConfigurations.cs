using FinanceManager.Domain.News;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class DisclosureConfiguration : IEntityTypeConfiguration<Disclosure>
{
    public void Configure(EntityTypeBuilder<Disclosure> entity)
    {
        // Id'yi veritabanı üretmez: KAP'ın bildirim numarasıdır.
        entity.Property(d => d.Id).ValueGeneratedNever();
        entity.Property(d => d.Company).HasMaxLength(200).IsRequired();
        entity.Property(d => d.StockCodes).HasMaxLength(200);
        entity.Property(d => d.Subject).HasMaxLength(300).IsRequired();
        entity.Property(d => d.Summary).HasMaxLength(1000);
        entity.Property(d => d.DisclosureClass).HasMaxLength(10);
        entity.HasIndex(d => d.PublishedAt);

        // Hesaplanan özellikler, sütun değil.
        entity.Ignore(d => d.Url);
        entity.Ignore(d => d.Codes);
    }
}

public class NewsArticleConfiguration : IEntityTypeConfiguration<NewsArticle>
{
    public void Configure(EntityTypeBuilder<NewsArticle> entity)
    {
        entity.Property(a => a.Source).HasMaxLength(40).IsRequired();
        entity.Property(a => a.Title).HasMaxLength(400).IsRequired();
        entity.Property(a => a.Url).HasMaxLength(600).IsRequired();
        entity.Property(a => a.Summary).HasMaxLength(400);
        entity.Property(a => a.ImageUrl).HasMaxLength(600);
        entity.Property(a => a.Language).HasMaxLength(8).HasDefaultValue("tr");
        entity.Property(a => a.OriginalTitle).HasMaxLength(400);
        entity.HasIndex(a => a.NeedsTranslation).HasFilter("needs_translation");   // yalnızca bekleyenler
        entity.HasIndex(a => new { a.Section, a.PublishedAt });   // "bu bölümün son haberleri"
        entity.HasIndex(a => a.Url).IsUnique();   // aynı haber iki kez eklenmesin
        entity.HasIndex(a => a.PublishedAt);
    }
}
