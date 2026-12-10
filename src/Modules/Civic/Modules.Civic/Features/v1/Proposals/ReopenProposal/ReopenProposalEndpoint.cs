using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.ReopenProposal;

public static class ReopenProposalEndpoint
{
    internal static RouteHandlerBuilder MapReopenProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals/{proposalId:guid}/reopen",
                async (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new ReopenProposalCommand(proposalId), ct)))
            .WithName("ReopenProposal")
            .WithSummary("Reopen voting on a proposal (admin)")
            .RequirePermission(CivicPermissions.Proposals.Manage);
    }
}
