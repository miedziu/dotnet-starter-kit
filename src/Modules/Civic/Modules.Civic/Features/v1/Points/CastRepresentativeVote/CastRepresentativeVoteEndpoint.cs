using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.v1.Points;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Points.CastRepresentativeVote;

/// <summary>Body for a representative vote.</summary>
public sealed record CastRepresentativeVoteRequest(Guid RepresentativeId);

/// <summary>Commits the caller's whole balance to one representative.</summary>
public static class SetRepresentativeVoteEndpoint
{
    internal static RouteHandlerBuilder MapSetRepresentativeVoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/points/representative-vote",
                async (CastRepresentativeVoteRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new CastRepresentativeVoteCommand(request.RepresentativeId),
                        ct)))
            .WithName("CastRepresentativeVote")
            .WithSummary("Spend the whole points balance on a representative")
            .RequirePermission(Contracts.Authorization.CivicPermissions.Representatives.Vote);
    }
}
