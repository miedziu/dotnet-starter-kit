using System.Collections.ObjectModel;

namespace FSH.Modules.Identity.Authorization;

/// <summary>
/// External OAuth/OIDC providers (Google, Facebook, login.gov.pl via the
/// national node). A provider is only registered when its client credentials
/// are configured; secrets belong in environment variables / user-secrets,
/// never in appsettings. The product is single-tenant, so external sign-in
/// always lands in the root tenant.
/// </summary>
public sealed class ExternalAuthOptions
{
    public const string SectionName = "ExternalAuth";

    public ExternalProviderOptions Google { get; set; } = new();

    public ExternalProviderOptions Facebook { get; set; } = new();

    /// <summary>Generic OIDC slot for login.gov.pl (węzeł krajowy) — the route mObywatel federates through.</summary>
    public GovPlProviderOptions GovPl { get; set; } = new();

    /// <summary>
    /// Exact origins the post-login redirect (<c>returnUrl</c>) may point to.
    /// Anything else is rejected to prevent open-redirect abuse.
    /// </summary>
    public Collection<string> AllowedReturnOrigins { get; set; } = [];

    /// <summary>Providers with complete configuration: (provider id, scheme name, display name).</summary>
    public IReadOnlyList<ConfiguredExternalProvider> GetConfiguredProviders()
    {
        List<ConfiguredExternalProvider> providers = [];
        if (Google.IsConfigured)
        {
            providers.Add(new("google", ExternalAuthSchemes.Google, Google.DisplayName));
        }

        if (Facebook.IsConfigured)
        {
            providers.Add(new("facebook", ExternalAuthSchemes.Facebook, Facebook.DisplayName));
        }

        if (GovPl.IsConfigured)
        {
            providers.Add(new("govpl", ExternalAuthSchemes.GovPl, GovPl.DisplayName));
        }

        return providers;
    }

    public ConfiguredExternalProvider? FindProvider(string? providerId)
    {
        if (string.IsNullOrWhiteSpace(providerId))
        {
            return null;
        }

        return GetConfiguredProviders().FirstOrDefault(
            p => string.Equals(p.Id, providerId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Validates a post-login redirect target: absolute http(s) URI whose
    /// origin (scheme + host + port) is allow-listed. Falls back to the first
    /// allowed origin's OAuth callback page when the value is missing/invalid.
    /// </summary>
    public bool TryValidateReturnUrl(string? returnUrl, out string validated)
    {
        if (AllowedReturnOrigins.Count == 0)
        {
            validated = string.Empty;
            return false;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl)
            && Uri.TryCreate(returnUrl, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && AllowedReturnOrigins.Any(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out Uri? allowed)
                && string.Equals(allowed.Scheme, uri.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(allowed.Host, uri.Host, StringComparison.OrdinalIgnoreCase)
                && allowed.Port == uri.Port))
        {
            validated = uri.ToString();
            return true;
        }

        validated = string.Empty;
        return false;
    }

    public Uri GetDefaultReturnUrl()
    {
        string origin = AllowedReturnOrigins.FirstOrDefault()?.TrimEnd('/') ?? string.Empty;
        return new Uri($"{origin}/zaloguj-oauth", UriKind.Absolute);
    }
}

public sealed class ExternalProviderOptions
{
    public string DisplayName { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}

public sealed class GovPlProviderOptions
{
    public string DisplayName { get; set; } = "login.gov.pl";

    /// <summary>OIDC discovery authority of the national node (login.gov.pl).</summary>
    public string Authority { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Authority)
        && !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret);
}

/// <summary>One configured external provider as exposed to clients.</summary>
public sealed record ConfiguredExternalProvider(string Id, string Scheme, string DisplayName);

public static class ExternalAuthSchemes
{
    public const string Google = "Google";

    public const string Facebook = "Facebook";

    public const string GovPl = "GovPl";
}
