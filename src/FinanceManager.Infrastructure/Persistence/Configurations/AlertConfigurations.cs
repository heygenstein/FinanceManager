using FinanceManager.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class AlertRuleConfiguration : IEntityTypeConfiguration<AlertRule>
{
    public void Configure(EntityTypeBuilder<AlertRule> entity)
    {
        entity.Property(r => r.Symbol).HasMaxLength(20);
        entity.Property(r => r.Threshold).HasPrecision(20, 6);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> entity)
    {
        entity.Property(n => n.Title).HasMaxLength(300).IsRequired();
        entity.Property(n => n.Body).HasMaxLength(4000).IsRequired();
        entity.Property(n => n.Url).HasMaxLength(600);
        entity.Property(n => n.DedupKey).HasMaxLength(120).IsRequired();
        entity.HasIndex(n => n.DedupKey).IsUnique();   // aynı olay iki kez bildirilmesin
        entity.HasIndex(n => n.CreatedAt);

        // Kural silinirse bildirimleri kalsın, sadece bağlantı kopsun.
        entity.HasOne<AlertRule>().WithMany().HasForeignKey(n => n.AlertRuleId).OnDelete(DeleteBehavior.SetNull);
    }
}
