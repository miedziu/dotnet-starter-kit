using FSH.Modules.Civic.Contracts.v1.Points;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Points.GetRepresentativeSupport;

/// <summary>Public support totals for a representative.</summary>
public static class GetRepresentativeSupportEndpoint
{
    internal static RouteHandlerBuilder MapGetRepresentativeSupportEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/points/representatives/{representativeId:guid}",
                (Guid representativeId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetRepresentativeSupportQuery(representativeId), ct))
            .WithName("GetRepresentativeSupport")
            .WithSummary("Get a representative's points support (public)")
            .AllowAnonymous();
    }
}
