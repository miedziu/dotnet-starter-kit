using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.ListAdminCandidateSentiment;

/// <summary>Admin-only attributed sentiment moderation list.</summary>
public static class ListAdminCandidateSentimentEndpoint
{
    internal static RouteHandlerBuilder MapListAdminCandidateSentimentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates/{candidateId:guid}/sentiment/admin",
                async (Guid candidateId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new ListAdminCandidateSentimentQuery(candidateId), ct)))
            .WithName("ListAdminCandidateSentiment")
            .WithSummary("List attributed candidate sentiment (admin)")
            .RequirePermission(CivicPermissions.Users.ManageReputation);
    }
}
