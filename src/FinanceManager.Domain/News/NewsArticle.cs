namespace FinanceManager.Domain.News;

// RSS'ten gelen bir haber başlığı. Telif nedeniyle haberin metnini saklamıyoruz:
// sadece başlık, kaynak, zaman ve habere giden bağlantı.
public class NewsArticle
{
    public long Id { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTimeOffset PublishedAt { get; set; }
}
