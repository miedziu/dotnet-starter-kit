using FSH.Modules.Civic.Contracts.v1.Territories;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Territories.GetCountries;

/// <summary>Public country list (root territory level).</summary>
public static class GetCountriesEndpoint
{
    internal static RouteHandlerBuilder MapGetCountriesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/territories/countries",
                (IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetCountriesQuery(), ct))
            .WithName("GetCountries")
            .WithSummary("List countries (public)")
            .AllowAnonymous();
    }
}
