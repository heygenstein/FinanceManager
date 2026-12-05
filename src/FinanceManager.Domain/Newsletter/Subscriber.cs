namespace FinanceManager.Domain.Newsletter;

// Sabah bültenini e-postayla alan bir arkadaş. Adresler yalnızca bu bilgisayardaki veritabanında durur.
public class Subscriber
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;   // küçük harfe çevrilmiş
    public string? Name { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}
