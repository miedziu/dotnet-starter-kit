using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetMyCandidate;

/// <summary>Returns the caller's own candidate profile for the current election, when one exists.</summary>
public static class GetMyCandidateEndpoint
{
    internal static RouteHandlerBuilder MapGetMyCandidateEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates/me",
                (IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetMyCandidateQuery(), ct))
            .WithName("GetMyCandidate")
            .WithSummary("Get my candidate profile")
            .RequireAuthorization();
    }
}
