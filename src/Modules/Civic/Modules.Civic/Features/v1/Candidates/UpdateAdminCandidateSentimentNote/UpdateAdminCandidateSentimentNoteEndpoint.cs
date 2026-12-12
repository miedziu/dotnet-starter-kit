using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.UpdateAdminCandidateSentimentNote;

/// <summary>Body for Admin note replacement.</summary>
public sealed record UpdateAdminCandidateSentimentNoteRequest(string? Note);

/// <summary>Admin-only: replace a sentiment note's text.</summary>
public static class UpdateAdminCandidateSentimentNoteEndpoint
{
    internal static RouteHandlerBuilder MapUpdateAdminCandidateSentimentNoteEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/candidate-sentiment/{sentimentId:guid}/note",
                async (Guid sentimentId, UpdateAdminCandidateSentimentNoteRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new UpdateAdminCandidateSentimentNoteCommand(sentimentId, request.Note),
                        ct)))
            .WithName("UpdateAdminCandidateSentimentNote")
            .WithSummary("Edit a candidate sentiment note (admin)")
            .RequirePermission(CivicPermissions.Users.ManageReputation);
    }
}
