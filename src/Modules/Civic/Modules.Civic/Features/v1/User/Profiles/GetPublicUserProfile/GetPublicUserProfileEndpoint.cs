using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.GetPublicUserProfile;

/// <summary>Public profile of a Registered user, by handle.</summary>
public static class GetPublicUserProfileEndpoint
{
    internal static RouteHandlerBuilder MapGetPublicUserProfileEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/users/{userName}",
                async (string userName, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new GetPublicUserProfileQuery(userName), ct)))
            .WithName("GetPublicUserProfile")
            .WithSummary("Get a user's public profile by handle")
            .AllowAnonymous();
    }
}
