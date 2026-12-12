using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.GetCandidateSentiment;

/// <summary>Aggregate sentiment state for one candidate (public).</summary>
public static class GetCandidateSentimentEndpoint
{
    internal static RouteHandlerBuilder MapGetCandidateSentimentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates/{candidateId:guid}/sentiment",
                async (Guid candidateId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new GetCandidateSentimentQuery(candidateId), ct)))
            .WithName("GetCandidateSentiment")
            .WithSummary("Get candidate sentiment summary")
            .AllowAnonymous();
    }
}
