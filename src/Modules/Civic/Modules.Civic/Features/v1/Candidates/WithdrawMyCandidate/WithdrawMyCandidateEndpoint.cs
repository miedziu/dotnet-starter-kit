using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.WithdrawMyCandidate;

public static class UpdateMyCandidateWithdrawEndpoint
{
    internal static RouteHandlerBuilder MapUpdateMyCandidateWithdrawEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/candidates/me/withdraw",
                async (IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new WithdrawMyCandidateCommand(), ct)))
            .WithName("WithdrawMyCandidate")
            .WithSummary("Withdraw my candidate profile")
            .RequireAuthorization();
    }
}
