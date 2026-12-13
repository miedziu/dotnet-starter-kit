using FSH.Modules.Civic.Contracts.v1.Profiles;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Profiles.RequestAccountErasure;

/// <summary>Body for the erasure request (password step-up + confirmations).</summary>
public sealed record RequestAccountErasureRequest(
    string Password,
    bool ConfirmDeletion,
    bool ConfirmVotesDeleted,
    bool ConfirmIrreversible);

/// <summary>Requests erasure of the caller's account (30-day grace period).</summary>
public static class RequestAccountErasureEndpoint
{
    internal static RouteHandlerBuilder MapRequestAccountErasureEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/profile/me/erasure-request",
                async (RequestAccountErasureRequest request, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(
                        new RequestAccountErasureCommand(
                            request.Password,
                            request.ConfirmDeletion,
                            request.ConfirmVotesDeleted,
                            request.ConfirmIrreversible),
                        ct)))
            .WithName("RequestAccountErasure")
            .WithSummary("Request account erasure (30-day grace period)")
            .RequireAuthorization();
    }
}
