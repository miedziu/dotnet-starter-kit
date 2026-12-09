using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Web.Idempotency;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Representatives;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Representatives.CreateRepresentative;

/// <summary>Registers a candidate profile. Authentication required.</summary>
public static class CreateRepresentativeEndpoint
{
    internal static RouteHandlerBuilder MapCreateRepresentativeEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/representatives",
                async (CreateRepresentativeCommand command, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(command, ct)))
            .WithName("CreateRepresentative")
            .WithSummary("Register a candidate profile")
            .RequirePermission(CivicPermissions.Representatives.Create)
            .WithIdempotency();
    }
}
