using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetCandidateById;

/// <summary>Public candidate profile lookup.</summary>
public static class GetCandidateByIdEndpoint
{
    internal static RouteHandlerBuilder MapGetCandidateByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates/{candidateId:guid}",
                (Guid candidateId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCandidateByIdQuery(candidateId), ct))
            .WithName("GetCandidateById")
            .WithSummary("Get one candidate profile (public)")
            .AllowAnonymous();
    }
}
