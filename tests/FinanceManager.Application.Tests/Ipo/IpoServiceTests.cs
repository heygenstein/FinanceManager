using FinanceManager.Application.Ipo;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Tests.Ipo;

public class CompanyNameMatcherTests
{
    [Fact]
    public void Tokens_DropsCompanyTypeAndFillerWords()
    {
        Assert.Equal(["kisan", "inşaat", "mühendislik"], CompanyNameMatcher.Tokens("Kisan İnşaat Mühendislik Sanayi ve Ticaret A.Ş."));
    }

    [Fact]
    public void Key_IgnoresSpellingOfCompanyType()
    {
        Assert.Equal(CompanyNameMatcher.Key("Haver Farma İlaç A.Ş."), CompanyNameMatcher.Key("HAVER FARMA İLAÇ AŞ"));
    }

    [Fact]
    public void AppearsIn_FindsNameEvenWhenPdfCellsAreInterleaved()
    {
        // Gerçek bülten metni: tablo hücreleri karışık sırada çıkıyor.
        const string text = "1. Halka Açık Ortaklıkların Pay İhraçları ... Kayseri Şeker Tarım Ürünleri Lisanslı 30.000.000 80.000.000 50.000.000 - - Tahsisli Depoculuk AŞ";
        Assert.True(CompanyNameMatcher.AppearsIn("Kayseri Şeker Tarım Ürünleri Lisanslı Depoculuk A.Ş.", text));
        Assert.False(CompanyNameMatcher.AppearsIn("Kayseri Tekstil A.Ş.", text));
    }

    [Fact]
    public void AppearsIn_RequiresWordsSideBySide()
    {
        Assert.False(CompanyNameMatcher.AppearsIn("Club Jolly Turizm A.Ş.", "Club Med ve Jolly Tur ayrı şirketlerdir"));
    }
}

public class IpoListTests
{
    private static readonly DateTimeOffset Monday = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Tuesday = Monday.AddDays(1);

    [Fact]
    public void ApplyPendingList_AddsNewApplications()
    {
        var applications = new List<IpoApplication>();

        var changes = IpoService.ApplyPendingList(applications,
            [new("Multinet Kurumsal Hizmetleri A.Ş.", new(2023, 10, 17)), new("Haver Farma İlaç A.Ş.", new(2024, 11, 15))], Monday);

        Assert.Equal(2, changes);
        Assert.All(applications, a => Assert.Equal(IpoStatus.InReview, a.Status));
    }

    [Fact]
    public void ApplyPendingList_MarksMissingCompaniesAsLeftTheList()
    {
        var applications = new List<IpoApplication>();
        IpoService.ApplyPendingList(applications, [new("A Şirketi A.Ş.", new(2025, 1, 1)), new("B Şirketi A.Ş.", new(2025, 1, 2))], Monday);

        IpoService.ApplyPendingList(applications, [new("A Şirketi A.Ş.", new(2025, 1, 1))], Tuesday);

        var b = applications.Single(a => a.Company.StartsWith('B'));
        Assert.Equal(IpoStatus.LeftTheList, b.Status);
        Assert.Equal(Tuesday, b.RemovedAt);
        Assert.Equal(Tuesday, applications.Single(a => a.Company.StartsWith('A')).LastSeenAt);
    }

    [Fact]
    public void ApplyPendingList_EmptyList_DoesNotRemoveEveryone()
    {
        var applications = new List<IpoApplication>();
        IpoService.ApplyPendingList(applications, [new("A Şirketi A.Ş.", new(2025, 1, 1))], Monday);

        IpoService.ApplyPendingList(applications, [], Tuesday);   // sayfa okunamadı / yapısı değişti

        Assert.Equal(IpoStatus.InReview, applications.Single().Status);
    }

    [Fact]
    public void ApplyPendingList_ApprovedCompanyLeavingTheList_StaysApproved()
    {
        var approved = new IpoApplication { Id = 1, Company = "C Şirketi A.Ş.", Status = IpoStatus.Approved, ApprovalBulletinNo = "2026/80" };
        var applications = new List<IpoApplication> { approved };

        IpoService.ApplyPendingList(applications, [new("D Şirketi A.Ş.", new(2025, 1, 1))], Tuesday);

        Assert.Equal(IpoStatus.Approved, approved.Status);
        Assert.Equal(Tuesday, approved.RemovedAt);
    }

    [Fact]
    public void ApplyBulletin_ApprovesNamedApplications()
    {
        var applications = new List<IpoApplication>
        {
            new() { Company = "Kisan İnşaat Mühendislik Sanayi ve Ticaret A.Ş.", Status = IpoStatus.InReview },
            new() { Company = "Haver Farma İlaç A.Ş.", Status = IpoStatus.InReview },
        };
        var bulletin = new BulletinApprovals("2026/88", new(2026, 12, 4),
            "A. İZAHNAME / İHRAÇ BELGESİ ONAYLANAN 1. Payları Borsada İşlem Görmeyen Ortaklıkların Pay İhraçları Kisan İnşaat Mühendislik 120.000.000 Halka Arz", true);

        var changes = IpoService.ApplyBulletin(applications, bulletin, "https://spk.gov.tr/data/x/2026-88.pdf");

        Assert.Equal(1, changes);
        var kisan = applications[0];
        Assert.Equal(IpoStatus.Approved, kisan.Status);
        Assert.Equal("2026/88", kisan.ApprovalBulletinNo);
        Assert.Equal(new DateOnly(2026, 12, 4), kisan.ApprovedOn);
        Assert.Equal(IpoStatus.InReview, applications[1].Status);
    }

    [Fact]
    public void ApplyBulletin_WithoutShareIssues_ChangesNothing()
    {
        var applications = new List<IpoApplication> { new() { Company = "Kisan İnşaat A.Ş.", Status = IpoStatus.InReview } };
        var bulletin = new BulletinApprovals("2026/87", new(2026, 12, 1), "Kisan İnşaat tahvil ihracı", false);

        Assert.Equal(0, IpoService.ApplyBulletin(applications, bulletin, "u"));
    }

    [Theory]
    [InlineData("Pay  Satış Bilgi Formu", "Pay satış bilgi formu onayı için SPK'ya yapılan başvuru hakkında", true)]
    [InlineData("Fiyat Tespit Raporuna İlişkin Analist Raporu (Halka Arza Aracılık Eden Kuruluş Tarafından Hazırlanan)", "VAKFA Halka Arz Fiyat Tespit Raporu", true)]
    [InlineData("Sermaye Artırımından Elde Edilecek - Edilen Fonun Kullanımına İlişkin Rapor", "Halka Arzdan Elde Edilen Fonun Kullanımı", false)]
    [InlineData("Halka Arz Fiyatının Belirlenmesinde Esas Alınan Varsayımlara İlişkin Değerlendirme Raporu", "Gerçekleşme ve Değerlendirme Raporu", false)]
    [InlineData("Pay Dışında Sermaye Piyasası Aracı İşlemlerine İlişkin Bildirim (Faiz İçeren)", "Borçlanma Aracı İhracı Talep Toplama", false)]
    [InlineData("Özel Durum Açıklaması (Genel)", "Pay Satış Bilgi Formu Başvurusunun Geri Çekilmesi Hakkında", true)]
    [InlineData("İzahname-Özet (SPK Tarafından Onaylanan)", "Özet Hk.", false)]                                            // tahvil izahnamesi olabilir
    [InlineData("İzahname (Özet-SPK Onayına Sunulan)", "Goldman Sachs International - henüz onaylanmamış Özet", false)]
    [InlineData("İzahname (SPK Onayına Sunulan)", "Payların Halka Arzına İlişkin İzahname", true)]
    public void IsIpoProcessDisclosure_KeepsProcessStepsOnly(string subject, string summary, bool expected)
    {
        Assert.Equal(expected, IpoService.IsIpoProcessDisclosure(new Disclosure { Subject = subject, Summary = summary }));
    }
}
