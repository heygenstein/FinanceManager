using FinanceManager.Domain.News;

namespace FinanceManager.Application.News;

// KAP'ta günde yüzlerce bildirim yayımlanır; yarısından fazlası otomatik "devre kesici" ve form güncellemeleridir.
// Konu (subject) başlığına göre önem derecesi verilir. Kural tabanlı ve açıklanabilir: listeye bakan
// herkes hangi bildirimin neden "önemli" sayıldığını görebilir.
public static class DisclosureClassifier
{
    private static readonly string[] ImportantSubjects =
    [
        "Özel Durum Açıklaması",
        "Yeni İş İlişkisi",
        "Kar Payı",
        "Kâr Payı",
        "Sermaye Artırımı",
        "Finansal Rapor",
        "Haber ve Söylentilere",
        "Halka Arz",
        "Birleşme",
        "Bölünme",
        "Devralma",
        "Pay Satış Bilgi Formu",
        "Borsada İşlem Görmeye Başlama",
        "Sözleşme",
        "İhale",
    ];

    private static readonly string[] NoiseSubjects =
    [
        "Devre Kesici",
        "Şirket Genel Bilgi Formu",
        "Kurumsal Yönetim Bilgi Formu",
        "Pay Dışında Sermaye Piyasası Aracı",
        "İhraç Tavanı",
        "Varant",
        "Piyasa Yapıcılığı",
        "İhraç Belgesi",
        "BISTECH",
        "Merkezi Kayıt Kuruluşu",
        "Kamuyu Aydınlatma Platformu Duyurusu",
        "Temerrüt",
        "Fon Bilgi",
        "Portföy Dağılım",
    ];

    public static DisclosureImportance Classify(string subject)
    {
        // Gürültü önce kontrol edilir: önemli listesindeki geniş kelimeler ("Sözleşme", "Halka Arz") gürültü başlıklarında da
        // geçebilir. Bir başlık gürültü listesindeyse önemli sayılmaz.
        if (NoiseSubjects.Any(n => subject.Contains(n, StringComparison.OrdinalIgnoreCase)))
            return DisclosureImportance.Noise;
        if (ImportantSubjects.Any(i => subject.Contains(i, StringComparison.OrdinalIgnoreCase)))
            return DisclosureImportance.Important;
        return DisclosureImportance.Normal;
    }
}
