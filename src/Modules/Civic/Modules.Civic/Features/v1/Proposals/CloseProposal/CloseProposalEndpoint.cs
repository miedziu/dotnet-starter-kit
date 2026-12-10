using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.CloseProposal;

public static class CloseProposalEndpoint
{
    internal static RouteHandlerBuilder MapCloseProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals/{proposalId:guid}/close",
                async (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new CloseProposalCommand(proposalId), ct)))
            .WithName("CloseProposal")
            .WithSummary("Close voting on a proposal (admin)")
            .RequirePermission(CivicPermissions.Proposals.Manage);
    }
}
