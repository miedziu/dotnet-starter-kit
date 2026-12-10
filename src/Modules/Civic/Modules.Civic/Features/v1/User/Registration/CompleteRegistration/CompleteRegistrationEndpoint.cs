using FSH.Modules.Civic.Contracts.v1.Registration;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Civic.Features.v1.Registration.CompleteRegistration;

/// <summary>Body for registration step 3.</summary>
public sealed record CompleteRegistrationRequest(
    string UserName,
    string FirstName,
    string LastName,
    string? PhoneNumber);

/// <summary>Registration step 3: stores names/username and records the referral.</summary>
public static class FinalizeRegistrationEndpoint
{
    internal static RouteHandlerBuilder MapFinalizeRegistrationEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPut("/registration/step3",
                async (CompleteRegistrationRequest request, HttpContext http, IMediator mediator, CancellationToken ct) =>
                {
                    string token = http.Request.Headers["X-Registration-Token"].ToString();
                    var command = new CompleteRegistrationCommand(
                        token,
                        request.UserName,
                        request.FirstName,
                        request.LastName,
                        request.PhoneNumber);

                    return Results.Ok(await mediator.Send(command, ct));
                })
            .WithName("CompleteRegistration")
            .WithSummary("Finish registration (JWT + X-Registration-Token)")
            .RequireAuthorization();
    }
}
