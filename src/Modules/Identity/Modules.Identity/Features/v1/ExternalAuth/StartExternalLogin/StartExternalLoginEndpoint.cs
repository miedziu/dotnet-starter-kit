using FSH.Modules.Identity.Authorization;
using FSH.Modules.Identity.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace FSH.Modules.Identity.Features.v1.ExternalAuth.StartExternalLogin;

/// <summary>
/// Starts an external sign-in by challenging the browser with the provider.
/// The post-login <c>returnUrl</c> must point at an allow-listed origin
/// (see <c>ExternalAuth:AllowedReturnOrigins</c>); it is carried through the
/// callback and receives the tokens in its URL fragment.
/// </summary>
public static class StartExternalLoginEndpoint
{
    public static RouteHandlerBuilder MapStartExternalLoginEndpoint(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        return endpoints.MapGet("/auth/login/{provider}",
                ([FromRoute] string provider,
                 [FromQuery] string? returnUrl,
                 ExternalAuthService externalAuth) =>
                {
                    ConfiguredExternalProvider? configured = externalAuth.FindProvider(provider);
                    if (configured is null)
                    {
                        return Results.NotFound();
                    }

                    if (!externalAuth.TryValidateReturnUrl(returnUrl, out string validated))
                    {
                        return Results.BadRequest("Invalid returnUrl.");
                    }

                    var properties = new AuthenticationProperties
                    {
                        RedirectUri =
                            $"/api/v1/identity/auth/callback?returnUrl={Uri.EscapeDataString(validated)}",
                    };
                    properties.Items["returnUrl"] = validated;
                    return Results.Challenge(properties, [configured.Scheme]);
                })
            .WithName("ExternalLogin")
            .WithSummary("Start external sign-in (Google/Facebook/GovPl)")
            .AllowAnonymous();
    }
}
