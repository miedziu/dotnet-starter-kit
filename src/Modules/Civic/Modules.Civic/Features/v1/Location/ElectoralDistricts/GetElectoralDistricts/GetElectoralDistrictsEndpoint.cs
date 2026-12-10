using FSH.Modules.Civic.Contracts.v1.ElectoralDistricts;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.ElectoralDistricts.GetElectoralDistricts;

/// <summary>Public listing of the 41 electoral districts.</summary>
public static class GetElectoralDistrictsEndpoint
{
    internal static RouteHandlerBuilder MapGetElectoralDistrictsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/electoral-districts",
                (string? search, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetElectoralDistrictsQuery(search), ct))
            .WithName("GetElectoralDistricts")
            .WithSummary("List the 41 electoral districts (public)")
            .AllowAnonymous();
    }
}
