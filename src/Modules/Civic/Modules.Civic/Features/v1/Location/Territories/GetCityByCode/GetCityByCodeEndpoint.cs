using FSH.Modules.Civic.Contracts.v1.Territories;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCityByCode;

/// <summary>Fetches one city-level locality. Public.</summary>
public static class GetCityByCodeEndpoint
{
    internal static RouteHandlerBuilder MapGetCityByCodeEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/territories/cities/{code:int}",
                (int code, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCityByCodeQuery(code), ct))
            .WithName("GetCityByCode")
            .WithSummary("Get one city-level locality (public)")
            .AllowAnonymous();
    }
}
