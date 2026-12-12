using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.ListCandidateSentimentNotes;

/// <summary>Public anonymous sentiment notes for one candidate.</summary>
public static class ListCandidateSentimentNotesEndpoint
{
    internal static RouteHandlerBuilder MapListCandidateSentimentNotesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates/{candidateId:guid}/sentiment/notes",
                async (Guid candidateId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new ListCandidateSentimentNotesQuery(candidateId), ct)))
            .WithName("ListCandidateSentimentNotes")
            .WithSummary("List public anonymous sentiment notes")
            .AllowAnonymous();
    }
}
