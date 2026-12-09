using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.GetProposalById;

/// <summary>Public single-proposal lookup.</summary>
public static class GetProposalByIdEndpoint
{
    internal static RouteHandlerBuilder MapGetProposalByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/proposals/{proposalId:guid}",
                (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(new GetProposalByIdQuery(proposalId), ct))
            .WithName("GetProposalById")
            .WithSummary("Get one civic proposal (public)")
            .AllowAnonymous();
    }
}
