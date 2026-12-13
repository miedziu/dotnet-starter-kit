using FSH.Modules.Civic.Contracts.v1.Registration;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Registration.StartRegistration;

/// <summary>Body for registration step 1.</summary>
public sealed record StartRegistrationRequest(
    string Email,
    string Password,
    string ConfirmPassword,
    string? PhoneNumber,
    string[]? ReferralUserNames,
    string? RequiredName = null,
    bool TermsAccepted = false,
    bool PrivacyAccepted = false);

/// <summary>Anonymous registration step 1: creates the account and signs in.</summary>
public static class StartRegistrationEndpoint
{
    internal static RouteHandlerBuilder MapStartRegistrationEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/registration/step1",
                async (StartRegistrationRequest request, HttpContext http, IMediator mediator, CancellationToken ct) =>
                {
                    string origin = $"{http.Request.Scheme}://{http.Request.Host}";
                    var command = new StartRegistrationCommand(
                        request.Email,
                        request.Password,
                        request.ConfirmPassword,
                        request.PhoneNumber,
                        request.ReferralUserNames,
                        origin,
                        request.RequiredName,
                        request.TermsAccepted,
                        request.PrivacyAccepted,
                        http.Connection.RemoteIpAddress?.ToString());

                    return Results.Ok(await mediator.Send(command, ct));
                })
            .WithName("StartRegistration")
            .WithSummary("Start registration (public)")
            .AllowAnonymous();
    }
}
