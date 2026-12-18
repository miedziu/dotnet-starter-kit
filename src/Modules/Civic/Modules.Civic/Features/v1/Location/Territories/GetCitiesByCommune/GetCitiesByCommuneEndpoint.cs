using FSH.Modules.Civic.Contracts.v1.Territories;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCitiesByCommune;

/// <summary>Lists the city-level localities of one commune. Public.</summary>
public static class GetCitiesByCommuneEndpoint
{
    internal static RouteHandlerBuilder MapGetCitiesByCommuneEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/territories/communes/{communeCode:int}/cities",
                (int communeCode, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCitiesByCommuneQuery(communeCode), ct))
            .WithName("GetCitiesByCommune")
            .WithSummary("List the cities of a TERC commune (public)")
            .AllowAnonymous();
    }
}
