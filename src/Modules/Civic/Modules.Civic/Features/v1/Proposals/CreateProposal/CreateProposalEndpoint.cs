using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Web.Idempotency;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.CreateProposal;

/// <summary>Publishes a proposal. Requires an authenticated operator.</summary>
public static class CreateProposalEndpoint
{
    internal static RouteHandlerBuilder MapCreateProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals",
                async (CreateProposalCommand command, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(command, ct)))
            .WithName("CreateProposal")
            .WithSummary("Publish a civic proposal")
            .RequirePermission(CivicPermissions.Proposals.Create)
            .WithIdempotency();
    }
}
