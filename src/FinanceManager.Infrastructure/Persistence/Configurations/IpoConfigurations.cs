using FinanceManager.Domain.Ipo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class IpoApplicationConfiguration : IEntityTypeConfiguration<IpoApplication>
{
    public void Configure(EntityTypeBuilder<IpoApplication> entity)
    {
        entity.Property(a => a.Company).HasMaxLength(250).IsRequired();
        entity.Property(a => a.ApprovalBulletinNo).HasMaxLength(20);
        entity.Property(a => a.ApprovalBulletinUrl).HasMaxLength(400);
        entity.HasIndex(a => a.Status);
    }
}

public class SpkBulletinConfiguration : IEntityTypeConfiguration<SpkBulletin>
{
    public void Configure(EntityTypeBuilder<SpkBulletin> entity)
    {
        entity.HasKey(b => b.No);
        entity.Property(b => b.No).HasMaxLength(20);
        entity.Property(b => b.Url).HasMaxLength(400).IsRequired();
    }
}
