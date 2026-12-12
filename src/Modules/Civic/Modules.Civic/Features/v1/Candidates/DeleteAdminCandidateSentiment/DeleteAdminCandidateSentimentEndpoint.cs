using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentiment;

/// <summary>Admin-only: delete a whole candidate sentiment vote for abuse (−5 reputation once).</summary>
public static class DeleteAdminCandidateSentimentEndpoint
{
    internal static RouteHandlerBuilder MapDeleteAdminCandidateSentimentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/candidate-sentiment/{sentimentId:guid}",
                async (Guid sentimentId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new DeleteAdminCandidateSentimentCommand(sentimentId), ct)))
            .WithName("DeleteAdminCandidateSentiment")
            .WithSummary("Delete a candidate sentiment vote (admin)")
            .RequirePermission(CivicPermissions.Users.ManageReputation);
    }
}
