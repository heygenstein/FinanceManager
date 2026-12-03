using FinanceManager.Application.Alerts;

namespace FinanceManager.Api.Endpoints;

public static class AlertEndpoints
{
    public static RouteGroupBuilder MapAlertEndpoints(this RouteGroupBuilder api)
    {
        var alerts = api.MapGroup("/alerts");

        alerts.MapGet("/", (AlertService service, CancellationToken ct) => service.GetRulesAsync(ct));

        alerts.MapPost("/", async (CreateAlertRule request, AlertService service, CancellationToken ct) =>
        {
            var id = await service.CreateRuleAsync(request, ct);
            return TypedResults.Created($"/api/alerts/{id}", new { Id = id });
        });

        alerts.MapPatch("/{id:int}", async (int id, SetActiveRequest request, AlertService service, CancellationToken ct) =>
        {
            await service.SetActiveAsync(id, request.IsActive, ct);
            return TypedResults.NoContent();
        });

        alerts.MapDelete("/{id:int}", async (int id, AlertService service, CancellationToken ct) =>
        {
            await service.DeleteRuleAsync(id, ct);
            return TypedResults.NoContent();
        });

        // "Şimdi kontrol et": kuralları 5 dakikalık zamanlamayı beklemeden değerlendir.
        alerts.MapPost("/evaluate", async (AlertService service, CancellationToken ct) =>
            new { Created = await service.EvaluateAsync(ct) });

        // Telegram durumu ve deneme mesajı
        alerts.MapGet("/channels", (NotificationDispatcher dispatcher) => dispatcher.GetStatuses());
        alerts.MapPost("/channels/test", async (NotificationDispatcher dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendTestAsync(ct);
            return TypedResults.NoContent();
        });

        // Sabah özetini hemen üret (bugün zaten gönderildiyse tekrar göndermez).
        alerts.MapPost("/morning-summary", async (MorningSummaryService summary, CancellationToken ct) =>
            new { Created = await summary.SendAsync(ct) });

        var notifications = api.MapGroup("/notifications");

        notifications.MapGet("/", (int? limit, AlertService service, CancellationToken ct) =>
            service.GetNotificationsAsync(limit ?? 50, ct));

        notifications.MapGet("/unread-count", async (AlertService service, CancellationToken ct) =>
            new { Count = await service.CountUnreadAsync(ct) });

        notifications.MapPost("/read-all", async (AlertService service, CancellationToken ct) =>
        {
            await service.MarkAllReadAsync(ct);
            return TypedResults.NoContent();
        });

        return api;
    }
}

public record SetActiveRequest(bool IsActive);
