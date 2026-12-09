using FSH.Modules.Civic.Contracts.v1.Districts;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Districts.GetDistrictById;

/// <summary>Public single-district lookup.</summary>
public static class GetDistrictByIdEndpoint
{
    internal static RouteHandlerBuilder MapGetDistrictByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/districts/{districtId:guid}",
                (Guid districtId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetDistrictByIdQuery(districtId), ct))
            .WithName("GetDistrictById")
            .WithSummary("Get one electoral district (public)")
            .AllowAnonymous();
    }
}
