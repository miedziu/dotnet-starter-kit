using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetCandidateSupport;

/// <summary>Public support totals for a candidate.</summary>
public static class GetCandidateSupportEndpoint
{
    internal static RouteHandlerBuilder MapGetCandidateSupportEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates/{candidateId:guid}/support",
                (Guid candidateId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCandidateSupportQuery(candidateId), ct))
            .WithName("GetCandidateSupport")
            .WithSummary("Get a candidate's points support (public)")
            .AllowAnonymous();
    }
}
