using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.GetMyCivicProfile;

/// <summary>Returns the signed-in user's civic profile.</summary>
public static class GetMyCivicProfileEndpoint
{
    internal static RouteHandlerBuilder MapGetMyCivicProfileEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/profile/me",
                (IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetMyCivicProfileQuery(), ct))
            .WithName("GetMyCivicProfile")
            .WithSummary("Get the signed-in user's civic profile")
            .RequireAuthorization();
    }
}
