using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.SetProposalVote;

/// <summary>Body for casting or withdrawing a vote.</summary>
public sealed record SetProposalVoteRequest(bool Voted, bool? IsPublic = null);

/// <summary>Casts or withdraws the caller's vote. Sign-in is required.</summary>
public static class SetProposalVoteEndpoint
{
    internal static RouteHandlerBuilder MapSetProposalVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals/{proposalId:guid}/vote",
                async (Guid proposalId, SetProposalVoteRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new SetProposalVoteCommand(proposalId, request.Voted, request.IsPublic), ct)))
            .WithName("SetProposalVote")
            .WithSummary("Cast or withdraw a vote on a proposal")
            .RequirePermission(CivicPermissions.Proposals.Vote);
    }
}
