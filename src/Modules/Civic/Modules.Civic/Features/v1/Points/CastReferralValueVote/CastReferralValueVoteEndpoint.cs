using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.v1.Points;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Points.CastReferralValueVote;

/// <summary>Body for the referral-value vote.</summary>
public sealed record CastReferralValueVoteRequest(int Value);

/// <summary>Casts or changes the caller's referral-value vote.</summary>
public static class SetReferralValueVoteEndpoint
{
    internal static RouteHandlerBuilder MapSetReferralValueVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/points/referral-vote",
                async (CastReferralValueVoteRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new CastReferralValueVoteCommand(request.Value), ct)))
            .WithName("CastReferralValueVote")
            .WithSummary("Vote on how many points a referral is worth")
            .RequirePermission(Contracts.Authorization.CivicPermissions.Points.VoteReferralValue);
    }
}
