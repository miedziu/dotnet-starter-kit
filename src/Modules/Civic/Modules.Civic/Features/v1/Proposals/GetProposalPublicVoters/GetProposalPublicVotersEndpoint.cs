using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.GetProposalPublicVoters;

/// <summary>Publicly attributed voters of a published proposal.</summary>
public static class GetProposalPublicVotersEndpoint
{
    internal static RouteHandlerBuilder MapGetProposalPublicVotersEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/proposals/{proposalId:guid}/voters",
                async (Guid proposalId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new GetProposalPublicVotersQuery(proposalId), ct)))
            .WithName("GetProposalPublicVoters")
            .WithSummary("List public voters of a proposal")
            .AllowAnonymous();
    }
}
