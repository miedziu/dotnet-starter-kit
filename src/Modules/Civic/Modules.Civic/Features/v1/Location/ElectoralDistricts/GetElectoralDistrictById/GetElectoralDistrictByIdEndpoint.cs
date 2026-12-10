using FSH.Modules.Civic.Contracts.v1.ElectoralDistricts;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistrictById;

/// <summary>Public single-electoral-district lookup.</summary>
public static class GetElectoralDistrictByIdEndpoint
{
    internal static RouteHandlerBuilder MapGetElectoralDistrictByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/electoral-districts/{electoralDistrictId:guid}",
                (Guid electoralDistrictId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetElectoralDistrictByIdQuery(electoralDistrictId), ct))
            .WithName("GetElectoralDistrictById")
            .WithSummary("Get one electoral district (public)")
            .AllowAnonymous();
    }
}
