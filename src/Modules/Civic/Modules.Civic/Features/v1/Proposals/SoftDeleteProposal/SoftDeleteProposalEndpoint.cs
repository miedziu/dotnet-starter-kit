using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.SoftDeleteProposal;

public static class DeleteProposalEndpoint
{
    internal static RouteHandlerBuilder MapDeleteProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/proposals/{proposalId:guid}",
                async (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new SoftDeleteProposalCommand(proposalId), ct)))
            .WithName("SoftDeleteProposal")
            .WithSummary("Soft-delete a proposal (moderator or admin)")
            .RequireAuthorization();
    }
}
