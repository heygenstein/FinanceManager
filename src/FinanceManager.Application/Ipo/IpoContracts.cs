using FinanceManager.Application.News;
using FinanceManager.Domain.Ipo;

namespace FinanceManager.Application.Ipo;

public record PendingApplication(string Company, DateOnly AppliedOn);

public record BulletinLink(string No, string Url);

// Bültenin onaylar bölümü (A bölümü) — sadece bu kısım okunur.
public record BulletinApprovals(string No, DateOnly Date, string Text, bool HasShareIssues);

public interface ISpkSource
{
    Task<IReadOnlyList<PendingApplication>> GetPendingApplicationsAsync(CancellationToken cancellationToken = default);

    // En yeni önce.
    Task<IReadOnlyList<BulletinLink>> GetBulletinLinksAsync(int year, CancellationToken cancellationToken = default);

    Task<BulletinApprovals?> GetBulletinApprovalsAsync(BulletinLink link, CancellationToken cancellationToken = default);
}

public interface IIpoRepository
{
    Task<IReadOnlyList<IpoApplication>> GetAllAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IReadOnlyList<IpoApplication> applications, CancellationToken cancellationToken = default);

    Task<bool> IsBulletinProcessedAsync(string no, CancellationToken cancellationToken = default);
    Task AddBulletinAsync(SpkBulletin bulletin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SpkBulletin>> GetRecentBulletinsAsync(int count, CancellationToken cancellationToken = default);
}

public record IpoApplicationView(
    int Id,
    string Company,
    DateOnly AppliedOn,
    int DaysInReview,
    IpoStatus Status,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset? RemovedAt,
    string? ApprovalBulletinNo,
    DateOnly? ApprovedOn,
    string? ApprovalBulletinUrl);

public record IpoBoard(
    IReadOnlyList<IpoApplicationView> Approved,
    IReadOnlyList<IpoApplicationView> InReview,
    IReadOnlyList<IpoApplicationView> LeftTheList,
    IReadOnlyList<DisclosureView> KapActivity,
    IReadOnlyList<SpkBulletin> RecentBulletins);
