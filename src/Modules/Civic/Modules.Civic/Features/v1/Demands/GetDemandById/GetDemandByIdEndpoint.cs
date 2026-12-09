using FSH.Modules.Civic.Contracts.v1.Demands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Demands.GetDemandById;

/// <summary>Public single-demand lookup.</summary>
public static class GetDemandByIdEndpoint
{
    internal static RouteHandlerBuilder MapGetDemandByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/demands/{demandId:guid}",
                (Guid demandId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetDemandByIdQuery(demandId), ct))
            .WithName("GetDemandById")
            .WithSummary("Get one civic demand (public)")
            .AllowAnonymous();
    }
}
