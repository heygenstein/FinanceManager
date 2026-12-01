namespace FinanceManager.Domain.Ipo;

// SPK'ya yapılmış bir ilk halka arz başvurusu.
// Kaynak: SPK'nın "İlk halka arz başvurusu" listesi (incelemedeki şirketler) ve haftalık bültenler (onaylar).
public class IpoApplication
{
    public int Id { get; set; }
    public string Company { get; set; } = string.Empty;
    public DateOnly AppliedOn { get; set; }

    public IpoStatus Status { get; set; }

    // Listede ilk ve son görüldüğü an. Listeden çıkış, onay ya da geri çekilme demektir (hangisi olduğu bültenden anlaşılır).
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }

    // SPK onayının yayımlandığı bülten.
    public string? ApprovalBulletinNo { get; set; }
    public DateOnly? ApprovedOn { get; set; }
    public string? ApprovalBulletinUrl { get; set; }
}

public enum IpoStatus
{
    InReview = 0,         // SPK incelemesinde
    Approved = 1,         // SPK bülteninde onayı görüldü
    LeftTheList = 2       // listeden çıktı, bültende onayı bulunamadı (geri çekilmiş ya da onay farklı biçimde duyurulmuş olabilir)
}
