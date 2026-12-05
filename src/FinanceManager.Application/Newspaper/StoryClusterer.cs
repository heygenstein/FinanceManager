using System.Globalization;
using System.Text;
using FinanceManager.Application.News;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Newspaper;

public record StorySource(string Source, string Url);

// Gazetedeki bir haber: aynı olayı veren bir ya da daha çok kaynağın birleşimi.
public record Story(
    string Title,
    string? Summary,
    string? ImageUrl,
    NewsSection Section,
    DateTimeOffset PublishedAt,
    string Url,
    IReadOnlyList<StorySource> Sources,
    string? OriginalTitle = null)   // çevrilmiş haberin özgün başlığı
{
    public int SourceCount => Sources.Count;
}

// Aynı olayı veren haberleri birleştirir ve önem sırasına dizer.
// Önem = kaç farklı kaynağın verdiği (en güçlü sinyal) + fotoğraf + tazelik.
// Böylece günün manşeti bir editörün değil, kaynakların ortak tercihiyle seçilir.
public static class StoryClusterer
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Benzerlikte sayılmayan sık kelimeler.
    private static readonly HashSet<string> StopWords =
    [
        "ve", "ile", "bir", "için", "gibi", "daha", "çok", "olarak", "son", "dakika", "da", "de", "bu", "şu", "o",
        "ne", "mi", "mı", "mu", "mü", "en", "her", "kadar", "sonra", "önce", "yeni", "açıklama", "açıkladı", "dedi",
        "oldu", "olan", "etti", "eden", "yaptı", "geldi", "verdi", "aldı", "ilk", "iki", "üç",
    ];

    public const double SimilarityThreshold = 0.5;

    public static HashSet<string> Tokens(string title)
    {
        var text = new StringBuilder(title.Length);
        foreach (var ch in title.ToLower(Tr))
            text.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        return text.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3 && !StopWords.Contains(w))
            // Türkçe ekleri kabaca at: "Galatasaray'ın" ve "Galatasaray" aynı sayılsın (ilk 6 harf).
            .Select(w => w.Length > 6 ? w[..6] : w)
            .ToHashSet();
    }

    public static double Similarity(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0) return 0;
        var intersection = a.Count(b.Contains);
        return (double)intersection / (a.Count + b.Count - intersection);   // Jaccard
    }

    public static IReadOnlyList<Story> Cluster(IEnumerable<NewsArticle> articles, DateTimeOffset now)
    {
        var clusters = new List<(HashSet<string> Tokens, List<NewsArticle> Items)>();

        foreach (var article in articles.OrderByDescending(a => a.PublishedAt))
        {
            var tokens = Tokens(article.Title);
            var best = clusters
                .Select((c, i) => (Index: i, Score: Similarity(tokens, c.Tokens)))
                .Where(x => x.Score >= SimilarityThreshold)
                .OrderByDescending(x => x.Score)
                .FirstOrDefault();

            if (best.Score >= SimilarityThreshold && clusters[best.Index].Items[0].Section == article.Section)
                clusters[best.Index].Items.Add(article);
            else
                clusters.Add((tokens, [article]));
        }

        return MergeBySummary(clusters.Select(c => c.Items).ToList())
            .Select(ToStory)
            .OrderByDescending(s => Score(s, now))
            .ToList();
    }

    public const int MinSharedRareWords = 5;
    public const int MaxRareFrequency = 4;   // bir kelime en çok 4 haberde geçiyorsa "nadir"

    // İkinci aşama: başlıkları farklı yazılmış aynı haberi özetten yakalar.
    // "Yaptırdığım herhangi bir işlem yok" ile "Fahriye Evcen'den estetik iddialarına yanıt" aynı haberdir:
    // özetlerde ikisinde de "Fahriye, Evcen, estetik, herhangi, işlem" geçer ve bu kelimeler o gün az haberde geçer.
    // Nadirlik sınırı 2 değil 4: aynı haberi 3 kaynak verince kelimeleri de 3 haberde geçer.
    // Kural (5 Aralık haberleriyle ölçüldü; 45 birleştirmenin 44ü doğru): en çok 4 haberde geçen (nadir)
    // en az 5 ortak kelime, bunlardan biri başlıkta, ve haberler farklı kaynaklardan. "Süper Lig, hafta" gibi sık kelimeler sayılmaz;
    // tek kaynağın her özete koyduğu kalıp cümleler de "farklı kaynak" şartıyla elenir.
    private static List<List<NewsArticle>> MergeBySummary(List<List<NewsArticle>> clusters)
    {
        var titles = clusters.Select(c => c.SelectMany(a => Tokens(a.Title)).ToHashSet()).ToList();
        var bodies = clusters.Select((c, i) => c.SelectMany(a => Tokens(a.Summary ?? "")).Concat(titles[i]).ToHashSet()).ToList();
        var frequency = bodies.SelectMany(b => b).CountBy(t => t).ToDictionary(x => x.Key, x => x.Value);

        var parent = Enumerable.Range(0, clusters.Count).ToArray();
        int Root(int i) => parent[i] == i ? i : parent[i] = Root(parent[i]);

        for (var a = 0; a < clusters.Count; a++)
        for (var b = a + 1; b < clusters.Count; b++)
        {
            if (clusters[a][0].Section != clusters[b][0].Section) continue;
            if (clusters[a].Any(x => clusters[b].Any(y => y.Source == x.Source))) continue;

            var rare = bodies[a].Where(t => bodies[b].Contains(t) && frequency[t] <= MaxRareFrequency).ToList();
            if (rare.Count >= MinSharedRareWords && rare.Any(t => titles[a].Contains(t) || titles[b].Contains(t)))
                parent[Root(b)] = Root(a);
        }

        return clusters
            .Select((c, i) => (Root: Root(i), Items: c))
            .GroupBy(x => x.Root)
            .Select(g => g.SelectMany(x => x.Items).ToList())
            .ToList();
    }

    public static double Score(Story story, DateTimeOffset now)
    {
        var hours = Math.Max(0, (now - story.PublishedAt).TotalHours);
        return story.SourceCount * 3.0 + (story.ImageUrl is null ? 0 : 1) + (story.Summary is null ? 0 : 0.5) - hours / 6.0;
    }

    private static Story ToStory(List<NewsArticle> items)
    {
        // Gösterilecek başlık/özet/fotoğraf: fotoğraflı ve özeti olan haber tercih edilir.
        var main = items
            .OrderByDescending(a => a.ImageUrl is not null)
            .ThenByDescending(a => a.Summary?.Length ?? 0)
            .ThenByDescending(a => a.PublishedAt)
            .First();

        var sources = items
            .GroupBy(a => a.Source)
            .Select(g => new StorySource(g.Key, g.OrderByDescending(a => a.PublishedAt).First().Url))
            .ToList();

        return new Story(
            main.Title,
            main.Summary ?? items.FirstOrDefault(a => a.Summary is not null)?.Summary,
            ImageQuality.Upgrade(main.ImageUrl ?? items.FirstOrDefault(a => a.ImageUrl is not null)?.ImageUrl),
            main.Section,
            items.Max(a => a.PublishedAt),
            main.Url,
            sources,
            main.OriginalTitle);
    }
}
