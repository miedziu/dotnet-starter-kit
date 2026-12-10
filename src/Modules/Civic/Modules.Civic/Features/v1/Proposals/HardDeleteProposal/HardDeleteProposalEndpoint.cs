using FSH.Framework.Shared.Identity.Authorization;
using FSH.Modules.Civic.Contracts.Authorization;
using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.HardDeleteProposal;

public static class DeleteProposalHardEndpoint
{
    internal static RouteHandlerBuilder MapDeleteProposalHardEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/proposals/{proposalId:guid}/hard",
                async (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                {
                    await mediator.Send(new HardDeleteProposalCommand(proposalId), ct);
                    return Results.NoContent();
                })
            .WithName("HardDeleteProposal")
            .WithSummary("Hard-delete a proposal and penalise its author (admin)")
            .RequirePermission(CivicPermissions.Proposals.Manage);
    }
}
