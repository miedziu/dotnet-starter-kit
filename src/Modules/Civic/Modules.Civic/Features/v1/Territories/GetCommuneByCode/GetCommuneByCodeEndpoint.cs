using FSH.Modules.Civic.Contracts.v1.Territories;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCommuneByCode;

/// <summary>Fetches one TERC commune. Public.</summary>
public static class GetCommuneByCodeEndpoint
{
    internal static RouteHandlerBuilder MapGetCommuneByCodeEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/territories/communes/{code:int}",
                (int code, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCommuneByCodeQuery(code), ct))
            .WithName("GetCommuneByCode")
            .WithSummary("Get one TERC commune (public)")
            .AllowAnonymous();
    }
}
