using System.Text.RegularExpressions;

namespace FinanceManager.Application.News;

// Bazı akışlar küçük önizleme resmi verir (BBC: 240 piksel). Aynı resmin büyük sürümü adres değiştirilerek alınır.
public static partial class ImageQuality
{
    public static string? Upgrade(string? url)
    {
        if (url is null) return null;
        url = BbcSize().Replace(url, "$1/976/");
        return HurriyetSize().Replace(url, "$1/1200x675/");
    }

    // https://ichef.bbci.co.uk/ace/standard/240/cpsprodpb/... -> .../976/...
    [GeneratedRegex(@"^(https://ichef\.bbci\.co\.uk/(?:ace/standard|ace/ws|news))/\d{2,3}/")]
    private static partial Regex BbcSize();

    // https://image.hurimg.com/i/hurriyet/90/620x350/... -> .../1200x675/...
    [GeneratedRegex(@"^(https://image\.hurimg\.com/i/hurriyet/\d+)/\d{2,3}x\d{2,3}/")]
    private static partial Regex HurriyetSize();
}
