using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.CastCandidateSentiment;

/// <summary>Body for casting a candidate sentiment vote.</summary>
public sealed record CastCandidateSentimentRequest(string Sentiment, string? Note = null);

/// <summary>Records the caller's informational Like/Dislike on a candidate.</summary>
public static class SetCandidateSentimentEndpoint
{
    internal static RouteHandlerBuilder MapSetCandidateSentimentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/candidates/{candidateId:guid}/sentiment",
                async (Guid candidateId, CastCandidateSentimentRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new CastCandidateSentimentCommand(candidateId, request.Sentiment, request.Note),
                        ct)))
            .WithName("CastCandidateSentiment")
            .WithSummary("Cast a candidate sentiment vote")
            .RequirePermission(CivicPermissions.Candidates.Vote);
    }
}
