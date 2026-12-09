using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Demands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Demands.SetDemandVote;

/// <summary>Body for casting or withdrawing a vote.</summary>
public sealed record SetDemandVoteRequest(bool Voted);

/// <summary>Casts or withdraws the caller's vote. Sign-in is required.</summary>
public static class SetDemandVoteEndpoint
{
    internal static RouteHandlerBuilder MapSetDemandVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/demands/{demandId:guid}/vote",
                async (Guid demandId, SetDemandVoteRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new SetDemandVoteCommand(demandId, request.Voted), ct)))
            .WithName("SetDemandVote")
            .WithSummary("Cast or withdraw a vote on a demand")
            .RequirePermission(CivicPermissions.Demands.Vote);
    }
}
