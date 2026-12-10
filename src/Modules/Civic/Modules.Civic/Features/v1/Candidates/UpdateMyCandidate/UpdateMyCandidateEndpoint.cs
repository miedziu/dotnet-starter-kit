using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.UpdateMyCandidate;

/// <summary>Body for updating the caller's candidate profile.</summary>
public sealed record UpdateMyCandidateRequest(
    string FullName,
    string? Party = null,
    string? Bio = null,
    string? PhotoUrl = null,
    string? Email = null);

public static class UpdateMyCandidateEndpoint
{
    internal static RouteHandlerBuilder MapUpdateMyCandidateEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/candidates/me",
                async (UpdateMyCandidateRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new UpdateMyCandidateCommand(
                            request.FullName,
                            request.Party,
                            request.Bio,
                            request.PhotoUrl,
                            request.Email),
                        ct)))
            .WithName("UpdateMyCandidate")
            .WithSummary("Update my candidate profile")
            .RequireAuthorization();
    }
}
