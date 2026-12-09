using FSH.Modules.Civic.Contracts.v1.Districts;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Districts.GetDistricts;

/// <summary>Public listing of the 41 electoral districts.</summary>
public static class GetDistrictsEndpoint
{
    internal static RouteHandlerBuilder MapGetDistrictsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/districts",
                (string? search, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetDistrictsQuery(search), ct))
            .WithName("GetDistricts")
            .WithSummary("List the 41 electoral districts (public)")
            .AllowAnonymous();
    }
}
