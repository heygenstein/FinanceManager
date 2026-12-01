using FinanceManager.Application.Ipo;

namespace FinanceManager.Api.Endpoints;

public static class IpoEndpoints
{
    public static RouteGroupBuilder MapIpoEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/ipo", (IpoService service, CancellationToken ct) => service.GetBoardAsync(ct));
        return api;
    }
}
