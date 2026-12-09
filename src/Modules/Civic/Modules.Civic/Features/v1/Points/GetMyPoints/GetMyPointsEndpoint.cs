using FSH.Modules.Civic.Contracts.v1.Points;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Points.GetMyPoints;

/// <summary>Returns the caller's points position.</summary>
public static class GetMyPointsEndpoint
{
    internal static RouteHandlerBuilder MapGetMyPointsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/points/me",
                (IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetMyPointsQuery(), ct))
            .WithName("GetMyPoints")
            .WithSummary("Get the caller's points balance and votes")
            .RequireAuthorization();
    }
}
