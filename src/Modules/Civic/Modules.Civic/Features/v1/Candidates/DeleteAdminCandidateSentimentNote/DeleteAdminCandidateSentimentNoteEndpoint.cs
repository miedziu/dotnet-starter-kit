using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteAdminCandidateSentimentNote;

/// <summary>Admin-only: clear a sentiment note for abuse (−5 reputation once).</summary>
public static class DeleteAdminCandidateSentimentNoteEndpoint
{
    internal static RouteHandlerBuilder MapDeleteAdminCandidateSentimentNoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/candidate-sentiment/{sentimentId:guid}/note",
                async (Guid sentimentId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new DeleteAdminCandidateSentimentNoteCommand(sentimentId), ct)))
            .WithName("DeleteAdminCandidateSentimentNote")
            .WithSummary("Delete a candidate sentiment note (admin)")
            .RequirePermission(CivicPermissions.Users.ManageReputation);
    }
}
