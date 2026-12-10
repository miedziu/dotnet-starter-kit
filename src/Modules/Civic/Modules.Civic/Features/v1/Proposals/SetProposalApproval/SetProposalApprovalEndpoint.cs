using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.SetProposalApproval;

/// <summary>Body for an approval act.</summary>
public sealed record SetProposalApprovalRequest(bool Approve);

/// <summary>Approve or Disapprove a Pending proposal with reputation weight.</summary>
public static class SetProposalApprovalEndpoint
{
    internal static RouteHandlerBuilder MapSetProposalApprovalEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/proposals/{proposalId:guid}/approval",
                async (Guid proposalId, SetProposalApprovalRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new SetProposalApprovalCommand(proposalId, request.Approve), ct)))
            .WithName("SetProposalApproval")
            .WithSummary("Approve or disapprove a pending proposal")
            .RequireAuthorization();
    }
}
