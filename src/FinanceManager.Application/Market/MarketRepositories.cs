using FinanceManager.Domain.Market;

namespace FinanceManager.Application.Market;

// Piyasa modülünün veritabanı ihtiyaçları. Uygulaması: Infrastructure (EF Core + PostgreSQL).

public interface IInstrumentRepository
{
    Task<Instrument?> GetBySymbolAsync(string symbol, CancellationToken cancellationToken = default);
    Task<Instrument> AddAsync(Instrument instrument, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WatchlistItem>> GetWatchlistAsync(CancellationToken cancellationToken = default);
    Task<bool> IsInWatchlistAsync(int instrumentId, CancellationToken cancellationToken = default);
    Task AddToWatchlistAsync(int instrumentId, DateTimeOffset addedAt, CancellationToken cancellationToken = default);
    Task<bool> RemoveFromWatchlistAsync(int instrumentId, CancellationToken cancellationToken = default);
    Task<int> CountWatchlistAsync(CancellationToken cancellationToken = default);
}

public interface IPriceHistoryRepository
{
    Task<DateOnly?> GetLastDateAsync(int instrumentId, CancellationToken cancellationToken = default);

    // Aynı tarihli kayıt varsa günceller, yoksa ekler (gün içinde son günün fiyatı değişir).
    Task<int> UpsertAsync(int instrumentId, IReadOnlyList<DailyBar> bars, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PricePoint>> GetClosesAsync(int instrumentId, DateOnly from, CancellationToken cancellationToken = default);

    // Son bir yılın en yüksek ve en düşük değeri (52 hafta aralığı).
    Task<(decimal? High, decimal? Low)> GetRangeAsync(int instrumentId, DateOnly from, CancellationToken cancellationToken = default);
}

public interface ITcmbRateRepository
{
    Task<DateOnly?> GetLastDateAsync(CancellationToken cancellationToken = default);
    Task<int> UpsertAsync(TcmbBulletin bulletin, CancellationToken cancellationToken = default);
    Task<TcmbBulletin?> GetLatestAsync(CancellationToken cancellationToken = default);

    // Belirli bir tarihten önceki son bülten (günlük değişimi hesaplamak için).
    Task<TcmbBulletin?> GetLatestBeforeAsync(DateOnly date, CancellationToken cancellationToken = default);
}

public interface IDataSourceRunRepository
{
    Task<long> StartAsync(string source, DateTimeOffset startedAt, CancellationToken cancellationToken = default);
    Task FinishAsync(long runId, DateTimeOffset finishedAt, bool succeeded, int itemCount, string? error, CancellationToken cancellationToken = default);
    Task<DataSourceRun?> GetLastAsync(string source, CancellationToken cancellationToken = default);
    Task<DataSourceRun?> GetLastSuccessAsync(string source, CancellationToken cancellationToken = default);
}
