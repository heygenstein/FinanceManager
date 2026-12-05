using FinanceManager.Application.Newsletter;

namespace FinanceManager.Api.Endpoints;

public static class NewsletterEndpoints
{
    public static RouteGroupBuilder MapNewsletterEndpoints(this RouteGroupBuilder api)
    {
        var newsletter = api.MapGroup("/newsletter");

        newsletter.MapGet("/status", (NewsletterService service, CancellationToken ct) => service.GetStatusAsync(ct));
        newsletter.MapGet("/issues", (NewsletterService service, CancellationToken ct) => service.GetRecentIssuesAsync(ct));

        // Tarayıcıda açılan önizleme: arkadaşlara gidecek e-postanın aynısı.
        newsletter.MapGet("/preview", async (NewsletterService service, CancellationToken ct) =>
            Results.Content(await service.PreviewHtmlAsync(ct), "text/html; charset=utf-8"));

        newsletter.MapPost("/test", async (NewsletterService service, CancellationToken ct) =>
        {
            await service.SendTestAsync(ct);
            return TypedResults.NoContent();
        });

        // "Şimdi gönder": bugünün sayısı daha önce gönderilmediyse herkese gönderir.
        newsletter.MapPost("/send", async (NewsletterService service, CancellationToken ct) =>
            new { Sent = await service.SendDailyAsync(ct) });

        var subscribers = newsletter.MapGroup("/subscribers");
        subscribers.MapGet("/", (NewsletterService service, CancellationToken ct) => service.GetSubscribersAsync(ct));
        subscribers.MapPost("/", async (AddSubscriberRequest request, NewsletterService service, CancellationToken ct) =>
        {
            var id = await service.AddSubscriberAsync(request.Email ?? "", request.Name, ct);
            return TypedResults.Created($"/api/newsletter/subscribers/{id}", new { Id = id });
        });
        subscribers.MapPatch("/{id:int}", async (int id, SetSubscriberActiveRequest request, NewsletterService service, CancellationToken ct) =>
        {
            await service.SetActiveAsync(id, request.IsActive, ct);
            return TypedResults.NoContent();
        });
        subscribers.MapDelete("/{id:int}", async (int id, NewsletterService service, CancellationToken ct) =>
        {
            await service.RemoveSubscriberAsync(id, ct);
            return TypedResults.NoContent();
        });

        return api;
    }
}

public record AddSubscriberRequest(string? Email, string? Name);
public record SetSubscriberActiveRequest(bool IsActive);
