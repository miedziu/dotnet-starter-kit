using FSH.Modules.Civic.Contracts.v1.Territories;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCommunesByDistrict;

/// <summary>Lists the gminy of one TERC powiat. Public.</summary>
public static class GetCommunesByDistrictEndpoint
{
    internal static RouteHandlerBuilder MapGetCommunesByDistrictEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/territories/districts/{districtCode:int}/communes",
                (int districtCode, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCommunesByDistrictQuery(districtCode), ct))
            .WithName("GetCommunesByDistrict")
            .WithSummary("List the communes of a TERC powiat (public)")
            .AllowAnonymous();
    }
}
