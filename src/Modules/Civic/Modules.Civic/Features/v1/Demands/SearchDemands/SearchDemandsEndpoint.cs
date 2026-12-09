using FSH.Modules.Civic.Contracts.v1.Demands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Demands.SearchDemands;

/// <summary>Public demand listing. Voting still requires a session.</summary>
public static class SearchDemandsEndpoint
{
    internal static RouteHandlerBuilder MapSearchDemandsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/demands",
                (string? search, int pageNumber, int pageSize, string? sortBy, string? sortDir,
                 IMediator mediator, CancellationToken ct) =>
                    mediator.Send(
                        new SearchDemandsQuery(
                            search,
                            pageNumber == 0 ? 1 : pageNumber,
                            pageSize == 0 ? 20 : pageSize,
                            sortBy,
                            sortDir),
                        ct))
            .WithName("SearchDemands")
            .WithSummary("Search civic demands (public, paged)")
            .AllowAnonymous();
    }
}
