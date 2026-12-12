using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.SearchCandidates;

/// <summary>Public candidate search - no sign-in required.</summary>
public static class SearchCandidatesEndpoint
{
    internal static RouteHandlerBuilder MapSearchCandidatesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/candidates",
                (string? search, Guid? electoralDistrictId, int pageNumber, int pageSize,
                 string? sortBy, string? sortDir, string? tag, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(
                        new SearchCandidatesQuery(
                            search,
                            electoralDistrictId,
                            pageNumber == 0 ? 1 : pageNumber,
                            pageSize == 0 ? 20 : pageSize,
                            sortBy,
                            sortDir,
                            tag),
                        ct))
            .WithName("SearchCandidates")
            .WithSummary("Search candidate profiles (public, paged)")
            .AllowAnonymous();
    }
}
