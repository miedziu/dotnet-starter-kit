using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.CastCandidateVote;

/// <summary>Commits the caller's whole balance to one candidate in the current election.</summary>
public static class SetCandidateVoteEndpoint
{
    internal static RouteHandlerBuilder MapSetCandidateVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/candidates/{candidateId:guid}/vote",
                async (Guid candidateId, bool? isPublic, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new CastCandidateVoteCommand(candidateId, isPublic), ct)))
            .WithName("CastCandidateVote")
            .WithSummary("Spend the whole points balance on a candidate")
            .RequirePermission(CivicPermissions.Candidates.Vote);
    }
}
