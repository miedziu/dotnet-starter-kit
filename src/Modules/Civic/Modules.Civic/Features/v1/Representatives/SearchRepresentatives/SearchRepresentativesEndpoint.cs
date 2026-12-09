using FSH.Modules.Civic.Contracts.v1.Representatives;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Representatives.SearchRepresentatives;

/// <summary>Public candidate search - no sign-in required.</summary>
public static class SearchRepresentativesEndpoint
{
    internal static RouteHandlerBuilder MapSearchRepresentativesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/representatives",
                (string? search, Guid? electoralDistrictId, int pageNumber, int pageSize,
                 string? sortBy, string? sortDir, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(
                        new SearchRepresentativesQuery(
                            search,
                            electoralDistrictId,
                            pageNumber == 0 ? 1 : pageNumber,
                            pageSize == 0 ? 20 : pageSize,
                            sortBy,
                            sortDir),
                        ct))
            .WithName("SearchRepresentatives")
            .WithSummary("Search candidate profiles (public, paged)")
            .AllowAnonymous();
    }
}
