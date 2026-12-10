using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.RestoreProposal;

public static class RestoreProposalEndpoint
{
    internal static RouteHandlerBuilder MapRestoreProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals/{proposalId:guid}/restore",
                async (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new RestoreProposalCommand(proposalId), ct)))
            .WithName("RestoreProposal")
            .WithSummary("Restore a soft-deleted proposal (moderator or admin)")
            .RequireAuthorization();
    }
}
