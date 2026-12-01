using FinanceManager.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinanceManager.Infrastructure.Persistence.Configurations;

public class InstrumentConfiguration : IEntityTypeConfiguration<Instrument>
{
    public void Configure(EntityTypeBuilder<Instrument> entity)
    {
        entity.Property(i => i.Symbol).HasMaxLength(20).IsRequired();
        entity.HasIndex(i => i.Symbol).IsUnique();
        entity.Property(i => i.Name).HasMaxLength(120).IsRequired();
        entity.Property(i => i.Currency).HasMaxLength(10);
        entity.Property(i => i.Exchange).HasMaxLength(60);
        entity.Ignore(i => i.IsDelayed);   // hesaplanan özellik, sütun değil
    }
}

public class DailyPriceConfiguration : IEntityTypeConfiguration<DailyPrice>
{
    public void Configure(EntityTypeBuilder<DailyPrice> entity)
    {
        // Bileşik anahtar: bir aracın bir günde tek kaydı olur. Bu aynı zamanda (instrument_id, date) index'idir,
        // yani "şu aracın şu tarihten sonraki fiyatları" sorgusu hızlıdır.
        entity.HasKey(p => new { p.InstrumentId, p.Date });

        // Fiyatlar çok farklı ölçeklerde (0,0001 kripto ile 60.000 BTC): yüksek ölçek.
        entity.Property(p => p.Open).HasPrecision(20, 6);
        entity.Property(p => p.High).HasPrecision(20, 6);
        entity.Property(p => p.Low).HasPrecision(20, 6);
        entity.Property(p => p.Close).HasPrecision(20, 6);

        entity.HasOne(p => p.Instrument)
              .WithMany(i => i.Prices)
              .HasForeignKey(p => p.InstrumentId)
              .OnDelete(DeleteBehavior.Cascade);   // araç silinirse geçmişi de silinsin
    }
}

public class WatchlistItemConfiguration : IEntityTypeConfiguration<WatchlistItem>
{
    public void Configure(EntityTypeBuilder<WatchlistItem> entity)
    {
        entity.HasIndex(w => w.InstrumentId).IsUnique();   // aynı araç listede iki kez olmasın
        entity.HasOne(w => w.Instrument)
              .WithMany()
              .HasForeignKey(w => w.InstrumentId)
              .OnDelete(DeleteBehavior.Cascade);
    }
}

public class TcmbRateConfiguration : IEntityTypeConfiguration<TcmbRate>
{
    public void Configure(EntityTypeBuilder<TcmbRate> entity)
    {
        entity.HasKey(r => new { r.Date, r.CurrencyCode });
        entity.Property(r => r.CurrencyCode).HasMaxLength(3);
        entity.Property(r => r.Name).HasMaxLength(60);
        entity.Property(r => r.BulletinNo).HasMaxLength(20);
        entity.Property(r => r.ForexBuying).HasPrecision(18, 4);
        entity.Property(r => r.ForexSelling).HasPrecision(18, 4);
        entity.Property(r => r.BanknoteBuying).HasPrecision(18, 4);
        entity.Property(r => r.BanknoteSelling).HasPrecision(18, 4);
    }
}

public class DataSourceRunConfiguration : IEntityTypeConfiguration<DataSourceRun>
{
    public void Configure(EntityTypeBuilder<DataSourceRun> entity)
    {
        entity.Property(r => r.Source).HasMaxLength(40).IsRequired();
        entity.Property(r => r.Error).HasMaxLength(500);
        // "Bu kaynağın son çalışması" sorgusu için.
        entity.HasIndex(r => new { r.Source, r.StartedAt });
    }
}
