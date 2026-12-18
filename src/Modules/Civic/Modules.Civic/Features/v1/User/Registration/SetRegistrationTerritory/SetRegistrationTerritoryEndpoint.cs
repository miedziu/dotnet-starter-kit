using FSH.Modules.Civic.Contracts.v1.Registration;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Registration.SetRegistrationTerritory;

/// <summary>Body for registration step 2.</summary>
public sealed record SetRegistrationTerritoryRequest(
    int VoivodeshipCode,
    int DistrictCode,
    int? CommuneCode = null,
    int? CityCode = null);

/// <summary>Registration step 2: stores the chosen territory.</summary>
public static class SetRegistrationTerritoryEndpoint
{
    internal static RouteHandlerBuilder MapSetRegistrationTerritoryEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/registration/step2",
                async (SetRegistrationTerritoryRequest request, HttpContext http, IMediator mediator, CancellationToken ct) =>
                {
                    string token = http.Request.Headers["X-Registration-Token"].ToString();
                    var command = new SetRegistrationTerritoryCommand(
                        token,
                        request.VoivodeshipCode,
                        request.DistrictCode,
                        request.CommuneCode,
                        request.CityCode);

                    return Results.Ok(await mediator.Send(command, ct));
                })
            .WithName("SetRegistrationTerritory")
            .WithSummary("Store the chosen territory (JWT + X-Registration-Token)")
            .RequireAuthorization();
    }
}
