using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.SetVoteVisibilityDefaults;

/// <summary>Body for vote-visibility defaults.</summary>
public sealed record SetVoteVisibilityDefaultsRequest(
    bool ProposalVotesPublicByDefault,
    bool CandidateVotesPublicByDefault);

/// <summary>Updates the caller's per-type vote-visibility defaults.</summary>
public static class SetVoteVisibilityDefaultsEndpoint
{
    internal static RouteHandlerBuilder MapSetVoteVisibilityDefaultsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/profile/vote-visibility",
                async (SetVoteVisibilityDefaultsRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new SetVoteVisibilityDefaultsCommand(
                            request.ProposalVotesPublicByDefault,
                            request.CandidateVotesPublicByDefault),
                        ct)))
            .WithName("SetVoteVisibilityDefaults")
            .WithSummary("Set vote visibility defaults")
            .RequireAuthorization();
    }
}
