using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.WithdrawCandidateSentiment;

/// <summary>Withdraws the caller's candidate sentiment vote.</summary>
public static class DeleteCandidateSentimentEndpoint
{
    internal static RouteHandlerBuilder MapDeleteCandidateSentimentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/candidates/{candidateId:guid}/sentiment",
                async (Guid candidateId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new WithdrawCandidateSentimentCommand(candidateId), ct)))
            .WithName("WithdrawCandidateSentiment")
            .WithSummary("Withdraw a candidate sentiment vote")
            .RequirePermission(CivicPermissions.Candidates.Vote);
    }
}
