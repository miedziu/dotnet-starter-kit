using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.CancelAccountErasure;

/// <summary>Cancels the caller's pending erasure request.</summary>
public static class DeleteAccountErasureRequestEndpoint
{
    internal static RouteHandlerBuilder MapDeleteAccountErasureRequestEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/profile/me/erasure-cancel",
                async (IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new CancelAccountErasureCommand(), ct)))
            .WithName("CancelAccountErasure")
            .WithSummary("Cancel account erasure (grace period)")
            .RequireAuthorization();
    }
}
