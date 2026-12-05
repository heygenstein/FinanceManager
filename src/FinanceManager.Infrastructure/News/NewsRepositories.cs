using FinanceManager.Application.News;
using FinanceManager.Domain.News;
using FinanceManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceManager.Infrastructure.News;

public class DisclosureRepository(IDbContextFactory<FinanceDbContext> dbFactory) : IDisclosureRepository
{
    public async Task<DateTimeOffset?> GetLatestPublishedAtAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Disclosures.MaxAsync(d => (DateTimeOffset?)d.PublishedAt, cancellationToken);
    }

    public async Task<int> AddNewAsync(IReadOnlyList<Disclosure> disclosures, CancellationToken cancellationToken = default)
    {
        if (disclosures.Count == 0) return 0;
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        // Zaten kayıtlı olan Id'leri tek sorguda bul, sadece yenileri ekle.
        var ids = disclosures.Select(d => d.Id).ToList();
        var existing = await db.Disclosures.Where(d => ids.Contains(d.Id)).Select(d => d.Id).ToListAsync(cancellationToken);
        var known = existing.ToHashSet();

        var fresh = disclosures.Where(d => known.Add(d.Id)).ToList();   // aynı yanıtta tekrar edenleri de eler
        db.Disclosures.AddRange(fresh);
        await db.SaveChangesAsync(cancellationToken);
        return fresh.Count;
    }

    public async Task<IReadOnlyList<Disclosure>> GetSinceAsync(DateTimeOffset since, DisclosureImportance minimum, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Disclosures.AsNoTracking()
            .Where(d => d.PublishedAt >= since && d.Importance >= minimum)
            .OrderByDescending(d => d.PublishedAt)
            .ToListAsync(cancellationToken);
    }
}

public class NewsRepository(IDbContextFactory<FinanceDbContext> dbFactory) : INewsRepository
{
    public async Task<int> AddNewAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken = default)
    {
        if (articles.Count == 0) return 0;
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var urls = articles.Select(a => a.Url).ToList();
        var existing = await db.NewsArticles.Where(a => urls.Contains(a.Url)).ToListAsync(cancellationToken);
        var known = existing.Select(a => a.Url).ToHashSet();

        // Önceden fotoğrafsız/özetsiz kaydedilmiş haberleri tamamla (akış sonradan zenginleşmiş olabilir).
        var incoming = articles.GroupBy(a => a.Url).ToDictionary(g => g.Key, g => g.First());
        foreach (var old in existing)
        {
            var update = incoming[old.Url];
            old.ImageUrl ??= update.ImageUrl;
            old.Summary ??= update.Summary;
        }

        var fresh = articles.Where(a => known.Add(a.Url)).ToList();
        db.NewsArticles.AddRange(fresh);
        await db.SaveChangesAsync(cancellationToken);
        return fresh.Count;
    }

    public async Task<NewsArticle?> GetByUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsArticles.AsNoTracking().Where(a => a.Url == url).OrderByDescending(a => a.PublishedAt).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NewsArticle>> GetLatestAsync(int limit, NewsSection? section = null, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsArticles.AsNoTracking()
            .Where(a => section == null || a.Section == section)
            .OrderByDescending(a => a.PublishedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NewsArticle>> GetPendingTranslationAsync(int limit, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsArticles.AsNoTracking()
            .Where(a => a.NeedsTranslation)
            .OrderByDescending(a => a.PublishedAt)   // önce en yeniler (sabah gazetesine girecek olanlar)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveTranslationsAsync(IReadOnlyList<NewsArticle> articles, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.NewsArticles.UpdateRange(articles);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NewsArticle>> GetSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsArticles.AsNoTracking()
            .Where(a => a.PublishedAt >= since)
            .OrderByDescending(a => a.PublishedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> DeleteOlderThanAsync(DateTimeOffset cutoff, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.NewsArticles.Where(a => a.PublishedAt < cutoff).ExecuteDeleteAsync(cancellationToken);
    }
}
