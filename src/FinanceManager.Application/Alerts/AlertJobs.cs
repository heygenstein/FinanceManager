namespace FinanceManager.Application.Alerts;

// Alarm değerlendirmesi ve sabah özeti. Hangfire çağırır; sınıf Hangfire'ı bilmez.
public class AlertJobs(AlertService alerts, MorningSummaryService summary)
{
    public Task<int> EvaluateAsync(CancellationToken cancellationToken) => alerts.EvaluateAsync(cancellationToken);

    public Task<bool> SendMorningSummaryAsync(CancellationToken cancellationToken) => summary.SendAsync(cancellationToken);

    public Task<bool> SendMorningSummaryIfDueAsync(CancellationToken cancellationToken) => summary.SendIfDueAsync(cancellationToken);
}
