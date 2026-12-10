using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.UpdateProposal;

/// <summary>Body for editing a proposal.</summary>
public sealed record UpdateProposalRequest(string Title, string Description);

public static class UpdateProposalEndpoint
{
    internal static RouteHandlerBuilder MapUpdateProposalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/proposals/{proposalId:guid}",
                async (Guid proposalId, UpdateProposalRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new UpdateProposalCommand(proposalId, request.Title, request.Description),
                        ct)))
            .WithName("UpdateProposal")
            .WithSummary("Edit a proposal's title and description")
            .RequireAuthorization();
    }
}
