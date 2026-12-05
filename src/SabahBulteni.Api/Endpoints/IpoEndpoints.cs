using SabahBulteni.Application.Ipo;

namespace SabahBulteni.Api.Endpoints;

public static class IpoEndpoints
{
    public static RouteGroupBuilder MapIpoEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/ipo", (IpoService service, CancellationToken ct) => service.GetBoardAsync(ct));
        return api;
    }
}
