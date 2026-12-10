using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.ReactivateMyCandidate;

public static class UpdateMyCandidateReactivateEndpoint
{
    internal static RouteHandlerBuilder MapUpdateMyCandidateReactivateEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/candidates/me/reactivate",
                async (IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new ReactivateMyCandidateCommand(), ct)))
            .WithName("ReactivateMyCandidate")
            .WithSummary("Reactivate my candidate profile")
            .RequireAuthorization();
    }
}
