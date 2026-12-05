using FinanceManager.Domain.Newsletter;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class SubscriberConfiguration : IEntityTypeConfiguration<Subscriber>
{
    public void Configure(EntityTypeBuilder<Subscriber> entity)
    {
        entity.Property(s => s.Email).HasMaxLength(200).IsRequired();
        entity.HasIndex(s => s.Email).IsUnique();
        entity.Property(s => s.Name).HasMaxLength(80);
    }
}

public class NewsletterIssueConfiguration : IEntityTypeConfiguration<NewsletterIssue>
{
    public void Configure(EntityTypeBuilder<NewsletterIssue> entity)
    {
        entity.HasKey(i => i.Date);   // günde tek sayı
        entity.Property(i => i.Subject).HasMaxLength(300).IsRequired();
    }
}
