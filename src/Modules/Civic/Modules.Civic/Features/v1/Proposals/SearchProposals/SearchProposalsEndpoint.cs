using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.SearchProposals;

/// <summary>Public proposal listing. Voting still requires a session.</summary>
public static class SearchProposalsEndpoint
{
    internal static RouteHandlerBuilder MapSearchProposalsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/proposals",
                (string? search, int pageNumber, int pageSize, string? sortBy, string? sortDir,
                 string? scopeLevel, int? scopeId, string? scopeMode, string? tag,
                 IMediator mediator, CancellationToken ct) =>
                    mediator.Send(
                        new SearchProposalsQuery(
                            search,
                            pageNumber == 0 ? 1 : pageNumber,
                            pageSize == 0 ? 20 : pageSize,
                            sortBy,
                            sortDir,
                            scopeLevel,
                            scopeId,
                            scopeMode,
                            tag),
                        ct))
            .WithName("SearchProposals")
            .WithSummary("Search civic proposals (public, paged)")
            .AllowAnonymous();
    }
}
