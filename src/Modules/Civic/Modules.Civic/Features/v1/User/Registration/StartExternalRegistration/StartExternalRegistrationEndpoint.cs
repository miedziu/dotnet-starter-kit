using FSH.Modules.Civic.Contracts.v1.Registration;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Registration.StartExternalRegistration;

/// <summary>Body for external registration start.</summary>
public sealed record StartExternalRegistrationRequest(
    bool TermsAccepted = false,
    bool PrivacyAccepted = false);

/// <summary>Starts Civic registration for a signed-in external-auth user.</summary>
public static class StartExternalRegistrationEndpoint
{
    internal static RouteHandlerBuilder MapStartExternalRegistrationEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/registration/external-start",
                async (StartExternalRegistrationRequest request, IMediator mediator, CancellationToken ct) =>
                {
                    var command = new StartExternalRegistrationCommand(
                        request.TermsAccepted,
                        request.PrivacyAccepted);
                    return Results.Ok(await mediator.Send(command, ct));
                })
            .WithName("StartExternalRegistration")
            .WithSummary("Start registration for a signed-in external user")
            .RequireAuthorization();
    }
}
