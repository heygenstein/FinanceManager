using FinanceManager.Infrastructure.Ipo;

namespace FinanceManager.Infrastructure.Tests.Ipo;

public class SpkParserTests
{
    // SPK "İlk halka arz başvurusu" sayfasının tablo yapısı (sadeleştirilmiş).
    private const string PendingHtml = """
        <html><body><table>
          <tr><td> </td><td><strong>Şirketler</strong></td><td><div><strong>Başvuru</strong></div><div><strong>Tarihi</strong></div></td></tr>
          <tr><td>1</td><td>Multinet Kurumsal Hizmetleri A.Ş.</td><td>17.10.2023</td></tr>
          <tr><td>2</td><td>Elin Elektrik İnşaat
              Müşavirlik A.Ş.</td><td>23.09.2024</td></tr>
          <tr><td>3</td><td>Tarihi bozuk A.Ş.</td><td>yakında</td></tr>
        </table></body></html>
        """;

    private const string BulletinListHtml = """
        <a href="https://spk.gov.tr/data/6371f6d71b41c60e747e608d/2022-2026 STRATEJİK PLAN.pdf">Plan</a>
        <a href="https://spk.gov.tr/data/6b09e5fe8f95db29b4c8c2c9/2026-86.pdf">2026/86</a>
        <a href="/data/6b0e65438f95db11440f11cc/2026-87-.pdf">2026/87</a>
        <a href="/data/6b0e65438f95db11440f11cc/2026-87-.pdf">tekrar</a>
        <a href="/data/6aa/2025-12.pdf">geçen yıl</a>
        """;

    [Fact]
    public void ParsePendingApplications_ReadsNameAndDateAndSkipsBadRows()
    {
        var pending = SpkParser.ParsePendingApplications(PendingHtml);

        Assert.Equal(2, pending.Count);
        Assert.Equal("Multinet Kurumsal Hizmetleri A.Ş.", pending[0].Company);
        Assert.Equal(new DateOnly(2023, 10, 17), pending[0].AppliedOn);
        Assert.Equal("Elin Elektrik İnşaat Müşavirlik A.Ş.", pending[1].Company);   // satır sonu boşluğa döner
    }

    [Fact]
    public void ParseBulletinLinks_ReturnsThisYearsBulletinsNewestFirst()
    {
        var links = SpkParser.ParseBulletinLinks(BulletinListHtml, 2026, new Uri("https://spk.gov.tr/"));

        Assert.Equal(["2026/87", "2026/86"], links.Select(l => l.No));
        Assert.Equal("https://spk.gov.tr/data/6b0e65438f95db11440f11cc/2026-87-.pdf", links[0].Url);
    }

    [Fact]
    public void ParseBulletinApprovals_ReadsHeaderAndStopsBeforeNextSection()
    {
        // 2026/82 bülteninin ilk sayfasından kısaltılmış metin + kişi adları içeren B bölümü.
        const string text = "SERMAYE PİYASASI KURULU BÜLTENİ 2026/82 19/11/2026 A. İZAHNAME / İHRAÇ BELGESİ ONAYLANAN SERMAYE PİYASASI ARAÇLARI " +
                            "1. Halka Açık Ortaklıkların Pay İhraçları Bursa Çimento Fabrikası 1.500.000.000 Halka Arz AŞ " +
                            "B. SUÇ DUYURUSU, İDARİ PARA CEZASI Ahmet ÖRNEK 12*******34";

        var approvals = SpkParser.ParseBulletinApprovals(text, "?");

        Assert.NotNull(approvals);
        Assert.Equal("2026/82", approvals.No);
        Assert.Equal(new DateOnly(2026, 11, 19), approvals.Date);
        Assert.True(approvals.HasShareIssues);
        Assert.Contains("Bursa Çimento", approvals.Text);
        Assert.DoesNotContain("ÖRNEK", approvals.Text);   // yaptırım bölümü alınmaz
    }

    [Fact]
    public void ParseBulletinApprovals_WithoutApprovalSection_HasNoShareIssues()
    {
        const string text = "SERMAYE PİYASASI KURULU BÜLTENİ 2026/84 23/11/2026 A. SUÇ DUYURUSU ...";

        var approvals = SpkParser.ParseBulletinApprovals(text, "?");

        Assert.NotNull(approvals);
        Assert.False(approvals.HasShareIssues);
        Assert.Equal("", approvals.Text);
    }

    [Fact]
    public void ParseBulletinApprovals_NotABulletin_ReturnsNull()
    {
        Assert.Null(SpkParser.ParseBulletinApprovals("Bu bir bülten değil", "?"));
    }
}
