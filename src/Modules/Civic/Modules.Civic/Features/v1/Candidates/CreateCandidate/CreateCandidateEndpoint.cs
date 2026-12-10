using FSH.Framework.Web.Idempotency;
using FSH.Modules.Civic.Contracts.v1.Candidates;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Candidates.CreateCandidate;

/// <summary>Body for creating the caller's own candidate profile.</summary>
public sealed record CreateCandidateRequest(
    string FullName,
    string? Party = null,
    string? Bio = null,
    string? PhotoUrl = null,
    string? Email = null,
    bool CastVoteOnMe = true);

/// <summary>Creates the caller's own candidate profile for the current election.</summary>
public static class CreateCandidateEndpoint
{
    internal static RouteHandlerBuilder MapCreateCandidateEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/candidates",
                async (CreateCandidateRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new CreateCandidateCommand(
                            request.FullName,
                            request.Party,
                            request.Bio,
                            request.PhotoUrl,
                            request.Email,
                            request.CastVoteOnMe),
                        ct)))
            .WithName("CreateCandidate")
            .WithSummary("Create your own candidate profile")
            .RequireAuthorization()
            .WithIdempotency();
    }
}
