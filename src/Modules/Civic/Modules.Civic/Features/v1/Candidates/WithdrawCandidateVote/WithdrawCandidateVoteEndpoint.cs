using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateVote;

/// <summary>Withdraws the caller's CandidateVote in the current election.</summary>
public static class DeleteCandidateVoteEndpoint
{
    internal static RouteHandlerBuilder MapDeleteCandidateVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/candidates/me/vote",
                async (IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new WithdrawCandidateVoteCommand(), ct)))
            .WithName("WithdrawCandidateVote")
            .WithSummary("Withdraw the candidate vote and free the balance")
            .RequirePermission(CivicPermissions.Candidates.Vote);
    }
}
