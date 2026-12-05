using FinanceManager.Application.Newspaper;

namespace FinanceManager.Api.Endpoints;

public static class NewspaperEndpoints
{
    public static RouteGroupBuilder MapNewspaperEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/newspaper");

        // Günün 8 sayfalık gazetesi: ön sayfa, gündem, ekonomi, magazin, spor.
        group.MapGet("/", (INewspaperBuilder builder, CancellationToken ct) => builder.BuildAsync(ct));

        return api;
    }
}
