using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.v1.Points;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Points.WithdrawRepresentativeVote;

/// <summary>Withdraws the caller's representative vote.</summary>
public static class DeleteRepresentativeVoteEndpoint
{
    internal static RouteHandlerBuilder MapDeleteRepresentativeVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/points/representative-vote",
                async (IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new WithdrawRepresentativeVoteCommand(), ct)))
            .WithName("WithdrawRepresentativeVote")
            .WithSummary("Withdraw the representative vote and free the balance")
            .RequirePermission(Contracts.Authorization.CivicPermissions.Representatives.Vote);
    }
}
