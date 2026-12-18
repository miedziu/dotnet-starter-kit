using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.ChangeTerritory;

/// <summary>Body for an address change.</summary>
public sealed record ChangeTerritoryRequest(
    int VoivodeshipCode,
    int DistrictCode,
    int? CommuneCode = null,
    int? CityCode = null);

/// <summary>Changes the Registered user's territory (district-changing moves are throttled).</summary>
public static class ChangeTerritoryEndpoint
{
    internal static RouteHandlerBuilder MapChangeTerritoryEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/profile/territory",
                async (ChangeTerritoryRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new ChangeTerritoryCommand(
                            request.VoivodeshipCode,
                            request.DistrictCode,
                            request.CommuneCode,
                            request.CityCode),
                        ct)))
            .WithName("ChangeTerritory")
            .WithSummary("Change the caller's territory")
            .RequireAuthorization();
    }
}
