using FSH.Modules.Civic.Contracts.v1.Proposals;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Proposals.ListPendingProposals;

/// <summary>Lists Pending proposals visible to the caller for approval.</summary>
public static class ListPendingProposalsEndpoint
{
    internal static RouteHandlerBuilder MapListPendingProposalsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapGet("/proposals/pending",
                (int? pageNumber, int? pageSize, IMediator mediator, CancellationToken ct) =>
                    mediator.Send(
                        new ListPendingProposalsQuery(
                            pageNumber ?? 1,
                            pageSize ?? 20),
                        ct))
            .WithName("ListPendingProposals")
            .WithSummary("List pending proposals for approval")
            .RequireAuthorization();
    }
}
