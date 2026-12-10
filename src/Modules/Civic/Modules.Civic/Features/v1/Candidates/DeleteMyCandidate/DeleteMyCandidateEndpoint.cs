using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.DeleteMyCandidate;

public static class DeleteMyCandidateEndpoint
{
    internal static RouteHandlerBuilder MapDeleteMyCandidateEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapDelete("/candidates/me",
                async (IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new DeleteMyCandidateCommand(), ct)))
            .WithName("DeleteMyCandidate")
            .WithSummary("Delete my candidate profile")
            .RequireAuthorization();
    }
}
