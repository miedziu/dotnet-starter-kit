using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FSH.Modules.Identity.Authorization;

/// <summary>
/// Registers external OAuth/OIDC schemes for the providers present in the
/// <c>ExternalAuth</c> configuration section. Unconfigured providers are
/// simply absent: their endpoints answer 404 and the portal hides the buttons.
/// All schemes sign into the Identity external cookie so the callback can use
/// <c>SignInManager.GetExternalLoginInfoAsync</c>.
/// </summary>
internal static class ExternalAuthExtensions
{
    internal static IServiceCollection ConfigureExternalAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<ExternalAuthOptions>()
            .BindConfiguration(ExternalAuthOptions.SectionName);

        ExternalAuthOptions options = configuration
            .GetSection(ExternalAuthOptions.SectionName)
            .Get<ExternalAuthOptions>() ?? new ExternalAuthOptions();

        AuthenticationBuilder builder = services.AddAuthentication();

        if (options.Google.IsConfigured)
        {
            builder.AddGoogle(ExternalAuthSchemes.Google, google =>
            {
                google.ClientId = options.Google.ClientId;
                google.ClientSecret = options.Google.ClientSecret;
                google.SignInScheme = IdentityConstants.ExternalScheme;
            });
        }

        if (options.Facebook.IsConfigured)
        {
            builder.AddFacebook(ExternalAuthSchemes.Facebook, facebook =>
            {
                facebook.ClientId = options.Facebook.ClientId;
                facebook.ClientSecret = options.Facebook.ClientSecret;
                facebook.SignInScheme = IdentityConstants.ExternalScheme;
                facebook.Fields.Add("first_name");
                facebook.Fields.Add("last_name");
            });
        }

        if (options.GovPl.IsConfigured)
        {
            builder.AddOpenIdConnect(ExternalAuthSchemes.GovPl, oidc =>
            {
                oidc.Authority = options.GovPl.Authority;
                oidc.ClientId = options.GovPl.ClientId;
                oidc.ClientSecret = options.GovPl.ClientSecret;
                oidc.ResponseType = "code";
                oidc.SignInScheme = IdentityConstants.ExternalScheme;
                oidc.SaveTokens = false;
                oidc.Scope.Clear();
                oidc.Scope.Add("openid");
                oidc.Scope.Add("profile");
                oidc.Scope.Add("email");
            });
        }

        return services;
    }

    internal static IReadOnlyList<ConfiguredExternalProvider> GetConfiguredProviders(
        this IOptions<ExternalAuthOptions> options) => options.Value.GetConfiguredProviders();
}
