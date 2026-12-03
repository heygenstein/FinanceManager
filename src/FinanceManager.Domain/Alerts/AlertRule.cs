namespace FinanceManager.Domain.Alerts;

// Kullanıcının kurduğu bir alarm kuralı: "THYAO 300 TL'nin altına düşerse haber ver" gibi.
public class AlertRule
{
    public int Id { get; set; }
    public AlertType Type { get; set; }

    // Fiyat kurallarında araç sembolü (Yahoo biçimi: THYAO.IS, BTC-USD, USDTRY=X).
    public string? Symbol { get; set; }

    // Fiyat seviyesi ya da yüzde eşiği (türüne göre).
    public decimal? Threshold { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastTriggeredAt { get; set; }
}

public enum AlertType
{
    PriceAbove = 0,          // fiyat eşiğin üstüne çıkınca
    PriceBelow = 1,          // fiyat eşiğin altına inince
    DailyMoveAbove = 2,      // günlük değişim (mutlak) eşik yüzdesini aşınca
    WatchlistDisclosure = 3, // takip listemdeki bir şirket KAP'a önemli/normal bildirim yapınca
    IpoApproved = 4,         // SPK bülteninde yeni halka arz onayı görülünce
    IpoApplication = 5       // SPK listesine yeni başvuru eklenince
}
