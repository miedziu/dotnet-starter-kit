using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Web.Idempotency;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Demands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Demands.CreateDemand;

/// <summary>Publishes a demand. Requires an authenticated operator.</summary>
public static class CreateDemandEndpoint
{
    internal static RouteHandlerBuilder MapCreateDemandEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/demands",
                async (CreateDemandCommand command, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(command, ct)))
            .WithName("CreateDemand")
            .WithSummary("Publish a civic demand")
            .RequirePermission(CivicPermissions.Demands.Create)
            .WithIdempotency();
    }
}
