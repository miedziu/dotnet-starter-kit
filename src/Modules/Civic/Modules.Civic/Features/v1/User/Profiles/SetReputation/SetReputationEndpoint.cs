using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.SetReputation;

/// <summary>Body for setting a user's reputation.</summary>
public sealed record SetReputationRequest(sbyte Value);

/// <summary>Admin-only: set a user's reputation to an absolute value in [-128, 127].</summary>
public static class SetReputationEndpoint
{
    internal static RouteHandlerBuilder MapSetReputationEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/users/{userId:guid}/reputation",
                async (Guid userId, SetReputationRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new SetReputationCommand(userId, request.Value), ct)))
            .WithName("SetReputation")
            .WithSummary("Set a user's reputation (admin)")
            .RequirePermission(CivicPermissions.Users.ManageReputation);
    }
}
