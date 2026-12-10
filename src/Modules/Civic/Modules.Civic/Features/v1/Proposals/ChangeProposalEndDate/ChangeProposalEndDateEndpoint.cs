using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.ChangeProposalEndDate;

/// <summary>Body for changing a dated proposal's end date.</summary>
public sealed record ChangeProposalEndDateRequest(DateTime EndDateUtc);

public static class ChangeProposalEndDateEndpoint
{
    internal static RouteHandlerBuilder MapChangeProposalEndDateEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/proposals/{proposalId:guid}/end-date",
                async (Guid proposalId, ChangeProposalEndDateRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new ChangeProposalEndDateCommand(proposalId, request.EndDateUtc),
                        ct)))
            .WithName("ChangeProposalEndDate")
            .WithSummary("Change a dated proposal's end date")
            .RequireAuthorization();
    }
}
