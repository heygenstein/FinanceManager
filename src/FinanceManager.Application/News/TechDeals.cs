using System.Globalization;
using System.Text.RegularExpressions;

namespace FinanceManager.Application.News;

// Fırsatlar sayfası için iki süzgeç:
// 1. İndirim topluluğunun akışında her şey var (kahve, deterjan, mont); yalnızca teknolojik ürünler alınır.
// 2. Teknoloji sitelerinin "X indirime girdi" haberleri teknoloji sayfası yerine Fırsatlar'a gider.
public static partial class TechDeals
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Türkçe ekleriyle eşleşir: "kulaklık" -> "kulaklığı" değil ama "kulaklıklar" olur; bu yüzden kök kısaltılmış yazıldı.
    private static readonly string[] Stems =
    [
        "telefon", "iphone", "ipad", "macbook", "airpods", "apple watch", "galaxy", "xiaomi", "redmi", "huawei", "oneplus",
        "laptop", "dizüstü", "notebook", "bilgisayar", "tablet", "monitör", "monitor", "ekran kart", "geforce", "radeon",
        "ryzen", "işlemci", "anakart", "nvme", "harddisk", "harici disk", "klavye", "kulaklı", "hoparlör", "soundbar",
        "televizyon", "akıllı saat", "akıllı bileklik", "smartwatch", "powerbank", "şarj", "adaptör", "router", "modem",
        "kamera", "webcam", "drone", "playstation", "xbox", "nintendo", "oyun konsol", "steam deck", "gamepad",
        "logitech", "razer", "steelseries", "hyperx", "lenovo", "samsung", "kindle", "projeksiyon", "yazıcı",
        "flash bellek", "usb bellek", "microsd", "raspberry", "arduino", "airtag", "anker", "baseus", "ugreen",
        "robot süpürge", "mekanik klavye", "oyuncu mouse", "kablosuz mouse", "ekran koruyucu",
    ];

    // Kısa ya da başka kelimelerin içinde geçebilen adlar: tam kelime olmalı ("ram" ≠ "program", "mac" ≠ "maç").
    private static readonly string[] Words =
    [
        "ssd", "hdd", "ram", "ddr4", "ddr5", "rtx", "gtx", "usb", "hdmi", "tv", "oled", "qled", "ps5", "ps4", "mouse",
        "asus", "msi", "acer", "hp", "dell", "monster", "casper", "sony", "jbl", "mac", "pixel", "poco", "intel", "nas",
        "wifi", "wi-fi", "mesh", "steam", "4k", "type-c",
    ];

    private static readonly Regex Product = new(
        $@"(?<![\p{{L}}\p{{N}}])({string.Join("|", Stems.Select(Regex.Escape))})" +
        $@"|(?<![\p{{L}}\p{{N}}])({string.Join("|", Words.Select(Regex.Escape))})(?![\p{{L}}\p{{N}}])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool IsTechProduct(string text) => Product.IsMatch(text.ToLower(Tr));

    // Teknoloji haberinin aslında bir indirim haberi olup olmadığı.
    public static bool IsDealHeadline(string title) => DealWords().IsMatch(title.ToLower(Tr));

    [GeneratedRegex(@"(?<![\p{L}])(indirim|tl.?(y[ea]) (indi|düştü)|fiyatı düştü|fiyatı dibe|fiyatı yarı|black friday|efsane cuma|prime day|kupon|bedava|ücretsiz oldu|ücretsiz dağıt|fırsatı kaçırma|kampanya)")]
    private static partial Regex DealWords();
}
