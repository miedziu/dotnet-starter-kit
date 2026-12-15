using FSH.Modules.Identity.Domain;
using FSH.Modules.Identity.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Identity.Features.v1.ExternalAuth.ConfirmExternalLoginCallback;

/// <summary>
/// Provider callback: the external cookie set by the handler is exchanged for
/// a standard Identity token pair, delivered to the validated returnUrl in
/// the URL fragment. Failures redirect to the same page with an #error code.
/// </summary>
public static class ConfirmExternalLoginCallbackEndpoint
{
    public static RouteHandlerBuilder MapConfirmExternalLoginCallbackEndpoint(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet("/auth/callback",
                async ([FromQuery] string? returnUrl,
                       HttpContext httpContext,
                       SignInManager<FshUser> signInManager,
                       ExternalAuthService externalAuth,
                       CancellationToken ct) =>
                {
                    string validated = externalAuth.TryValidateReturnUrl(returnUrl, out string valid)
                        ? valid
                        : externalAuth.GetDefaultReturnUrl();

                    ExternalLoginInfo? info = await signInManager
                        .GetExternalLoginInfoAsync()
                        .ConfigureAwait(false);
                    if (info is null)
                    {
                        return Results.Redirect(ExternalAuthService.BuildErrorUrl(validated, "external_login_failed"));
                    }

                    try
                    {
                        string ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                        string userAgent = httpContext.Request.Headers.UserAgent.FirstOrDefault() ?? "unknown";
                        string redirectUrl = await externalAuth.CompleteExternalLoginAsync(
                                info, validated, ip, userAgent, ct)
                            .ConfigureAwait(false);
                        return Results.Redirect(redirectUrl);
                    }
                    finally
                    {
                        await httpContext.SignOutAsync(IdentityConstants.ExternalScheme)
                            .ConfigureAwait(false);
                    }
                })
            .WithName("ExternalLoginCallback")
            .WithSummary("External sign-in callback (issues JWT tokens)")
            .AllowAnonymous();
    }
}
