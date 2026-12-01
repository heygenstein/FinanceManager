using FinanceManager.Application.News;
using FinanceManager.Domain.Ipo;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Ipo;

public class IpoService(ISpkSource spk, IIpoRepository repository, IDisclosureRepository disclosures, TimeProvider time)
{
    // İlk çalıştırmada taranacak en fazla bülten sayısı (yaklaşık 1,5 ay).
    public const int MaxBulletinsPerRun = 12;

    public async Task<int> SyncAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var applications = (await repository.GetAllAsync(cancellationToken)).ToList();

        var changes = ApplyPendingList(applications, await spk.GetPendingApplicationsAsync(cancellationToken), now);
        changes += await ScanBulletinsAsync(applications, cancellationToken);

        await repository.SaveAsync(applications, cancellationToken);
        return changes;
    }

    // SPK listesini mevcut kayıtlarla karşılaştırır: yeni başvurular eklenir, listeden çıkanlar işaretlenir.
    // "static": veritabanı ve ağdan bağımsız, doğrudan test edilir.
    public static int ApplyPendingList(List<IpoApplication> applications, IReadOnlyList<PendingApplication> pending, DateTimeOffset now)
    {
        var changes = 0;
        var byKey = applications.ToDictionary(a => CompanyNameMatcher.Key(a.Company));
        var seen = new HashSet<string>();

        foreach (var p in pending)
        {
            var key = CompanyNameMatcher.Key(p.Company);
            if (!seen.Add(key)) continue;

            if (byKey.TryGetValue(key, out var existing))
            {
                existing.LastSeenAt = now;
                if (existing.Status == IpoStatus.LeftTheList)   // listeye geri döndü
                {
                    existing.Status = IpoStatus.InReview;
                    existing.RemovedAt = null;
                    changes++;
                }
            }
            else
            {
                applications.Add(new IpoApplication
                {
                    Company = p.Company, AppliedOn = p.AppliedOn, Status = IpoStatus.InReview,
                    FirstSeenAt = now, LastSeenAt = now
                });
                changes++;
            }
        }

        // Boş liste büyük ihtimalle sayfa değişikliği/okuma hatasıdır: herkesi "listeden çıktı" sayma.
        if (pending.Count == 0) return changes;

        foreach (var a in applications.Where(a => !seen.Contains(CompanyNameMatcher.Key(a.Company)) && a.RemovedAt is null))
        {
            a.RemovedAt = now;
            if (a.Status == IpoStatus.InReview) a.Status = IpoStatus.LeftTheList;
            changes++;
        }
        return changes;
    }

    // Bültenin onaylar bölümünde adı geçen başvurular "onaylandı" olur.
    public static int ApplyBulletin(List<IpoApplication> applications, BulletinApprovals bulletin, string url)
    {
        if (!bulletin.HasShareIssues) return 0;
        var changes = 0;
        foreach (var a in applications.Where(a => a.Status != IpoStatus.Approved))
        {
            if (!CompanyNameMatcher.AppearsIn(a.Company, bulletin.Text)) continue;
            a.Status = IpoStatus.Approved;
            a.ApprovalBulletinNo = bulletin.No;
            a.ApprovedOn = bulletin.Date;
            a.ApprovalBulletinUrl = url;
            changes++;
        }
        return changes;
    }

    private async Task<int> ScanBulletinsAsync(List<IpoApplication> applications, CancellationToken cancellationToken)
    {
        var year = time.GetLocalNow().Year;
        var links = (await spk.GetBulletinLinksAsync(year, cancellationToken)).Take(MaxBulletinsPerRun).ToList();
        var changes = 0;

        // Eskiden yeniye: aynı şirket birden çok bültende geçerse ilk onay bülteni kalsın.
        foreach (var link in Enumerable.Reverse(links))
        {
            if (await repository.IsBulletinProcessedAsync(link.No, cancellationToken)) continue;

            var approvals = await spk.GetBulletinApprovalsAsync(link, cancellationToken);
            if (approvals is null) continue;

            changes += ApplyBulletin(applications, approvals, link.Url);
            await repository.AddBulletinAsync(new SpkBulletin
            {
                No = approvals.No, Date = approvals.Date, Url = link.Url,
                ProcessedAt = time.GetUtcNow(), HasShareIssues = approvals.HasShareIssues
            }, cancellationToken);
        }
        return changes;
    }

    // --- Okuma ---

    // KAP'taki halka arz süreci bildirimleri. Halka arz SONRASI dönemsel raporlar (fon kullanımı,
    // varsayımların gerçekleşmesi) süreci değil geçmişi anlattığı için dışarıda.
    // Kendi başına halka arz sürecine özgü ifadeler.
    private static readonly string[] IpoSpecific = ["Satış Bilgi Formu", "Fiyat Tespit Raporu", "Borsada İşlem Görmeye"];

    // Bunlar tahvil, varant gibi başka araçlar için de kullanılır; ancak metinde pay/halka arz da geçiyorsa alınır.
    private static readonly string[] Ambiguous = ["İzahname", "Talep Toplama"];
    private static readonly string[] ShareContext = ["Halka Arz", "Pay Satış", "Payların", "Pay İhrac"];

    private static readonly string[] Excluded =
        ["Fonun Kullanım", "Gerçekleşme", "Varsayımlara İlişkin Değerlendirme", "Borçlanma", "Tahvil", "Bono", "Varant", "Sertifika"];

    public static bool IsIpoProcessDisclosure(Disclosure d)
    {
        var text = $"{d.Subject} {d.Summary}";
        bool Has(IEnumerable<string> words) => words.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));

        if (Has(Excluded)) return false;
        return Has(IpoSpecific) || (Has(Ambiguous) && Has(ShareContext));
    }

    public async Task<IpoBoard> GetBoardAsync(CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var applications = await repository.GetAllAsync(cancellationToken);

        IpoApplicationView View(IpoApplication a) => new(
            a.Id, a.Company, a.AppliedOn,
            (a.ApprovedOn ?? today).DayNumber - a.AppliedOn.DayNumber,
            a.Status, a.FirstSeenAt, a.RemovedAt, a.ApprovalBulletinNo, a.ApprovedOn, a.ApprovalBulletinUrl);

        var recent = now.AddDays(-180);
        var kap = (await disclosures.GetSinceAsync(now.AddDays(-30), DisclosureImportance.Noise, cancellationToken))
            .Where(IsIpoProcessDisclosure)
            .Take(40)
            .Select(d => new DisclosureView(d.Id, d.PublishedAt, d.Company, d.Codes.ToList(), d.Subject, d.Summary, d.Importance, d.Url, false))
            .ToList();

        return new IpoBoard(
            Approved: applications.Where(a => a.Status == IpoStatus.Approved && a.ApprovedOn >= DateOnly.FromDateTime(recent.UtcDateTime))
                .OrderByDescending(a => a.ApprovedOn).Select(View).ToList(),
            InReview: applications.Where(a => a.Status == IpoStatus.InReview)
                .OrderByDescending(a => a.AppliedOn).Select(View).ToList(),
            LeftTheList: applications.Where(a => a.Status == IpoStatus.LeftTheList && a.RemovedAt >= recent)
                .OrderByDescending(a => a.RemovedAt).Select(View).ToList(),
            KapActivity: kap,
            RecentBulletins: await repository.GetRecentBulletinsAsync(8, cancellationToken));
    }
}
