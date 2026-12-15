using FSH.Framework.Shared.Multitenancy;
using FSH.Modules.Auditing.Contracts;
using FSH.Modules.Identity.Authorization;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using FSH.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Claims;
using System.Text;

namespace FSH.Modules.Identity.Services;

/// <summary>
/// Completes an external sign-in: resolves (or creates) the Identity user via
/// the existing external-auth registration path, links the external login,
/// then issues the same JWT pair as password sign-in and builds the portal
/// callback redirect (tokens in the URL fragment, never in a query string).
/// Two-factor users are refused here — external login never bypasses TOTP;
/// they sign in with password + code instead.
/// </summary>
internal sealed class ExternalAuthService(
    UserManager<FshUser> userManager,
    IUserRegistrationService registrationService,
    IIdentityService identityService,
    ITokenService tokenService,
    ISessionService sessionService,
    ISecurityAudit securityAudit,
    IOptions<ExternalAuthOptions> options,
    ILogger<ExternalAuthService> logger)
{
    private readonly ExternalAuthOptions _options = options.Value;

    public IReadOnlyList<ExternalProviderDto> GetConfiguredProviders() =>
    [
        .. _options.GetConfiguredProviders()
            .Select(p => new ExternalProviderDto(p.Id, p.DisplayName)),
    ];

    public ConfiguredExternalProvider? FindProvider(string? providerId) =>
        _options.FindProvider(providerId);

    public bool TryValidateReturnUrl(string? returnUrl, out string validated) =>
        _options.TryValidateReturnUrl(returnUrl, out validated);

    public string GetDefaultReturnUrl() => _options.GetDefaultReturnUrl().ToString();

    public async Task<string> CompleteExternalLoginAsync(
        ExternalLoginInfo info,
        string validatedReturnUrl,
        string ip,
        string userAgent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(info);

        // Never link an account by an email the provider did not verify: that
        // would let anyone who can register a look-alike external account
        // take over the matching local account.
        string? emailVerified = info.Principal.FindFirstValue("email_verified");
        if (emailVerified is not null
            && !string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(emailVerified, "1", StringComparison.Ordinal))
        {
            return BuildErrorUrl(validatedReturnUrl, "email_not_verified");
        }

        string? email = info.Principal.FindFirstValue(ClaimTypes.Email)
            ?? info.Principal.FindFirstValue("email");
        if (string.IsNullOrWhiteSpace(email))
        {
            return BuildErrorUrl(validatedReturnUrl, "email_missing");
        }

        string userId = await registrationService
            .GetOrCreateFromPrincipalAsync(info.Principal, cancellationToken)
            .ConfigureAwait(false);

        FshUser? user = await userManager.FindByIdAsync(userId).ConfigureAwait(false);
        if (user is null)
        {
            return BuildErrorUrl(validatedReturnUrl, "user_not_found");
        }

        if (!user.IsActive)
        {
            return BuildErrorUrl(validatedReturnUrl, "user_deactivated");
        }

        if (user.TwoFactorEnabled)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation(
                    "External sign-in for user {UserId} refused: two-factor is enabled", userId);
            }

            return BuildErrorUrl(validatedReturnUrl, "two_factor_required");
        }

        // The provider verified ownership of this email, so an existing
        // password account linked by email is confirmed by the same proof.
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            IdentityResult confirmed = await userManager.UpdateAsync(user).ConfigureAwait(false);
            if (!confirmed.Succeeded)
            {
                return BuildErrorUrl(validatedReturnUrl, "external_login_failed");
            }
        }

        FshUser? loginOwner = await userManager
            .FindByLoginAsync(info.LoginProvider, info.ProviderKey)
            .ConfigureAwait(false);
        if (loginOwner is not null && !string.Equals(loginOwner.Id, userId, StringComparison.Ordinal))
        {
            return BuildErrorUrl(validatedReturnUrl, "login_conflict");
        }

        if (loginOwner is null)
        {
            IdentityResult linked = await userManager.AddLoginAsync(user, info).ConfigureAwait(false);
            if (!linked.Succeeded)
            {
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning(
                        "Linking external login {Provider} for user {UserId} failed: {Errors}",
                        info.LoginProvider,
                        userId,
                        string.Join("; ", linked.Errors.Select(e => e.Description)));
                }

                return BuildErrorUrl(validatedReturnUrl, "login_link_failed");
            }
        }

        (string Subject, IEnumerable<Claim> Claims)? identityResult = await identityService
            .BuildClaimsForUserAsync(userId, MultitenancyConstants.Root.Id, cancellationToken)
            .ConfigureAwait(false);
        if (identityResult is null)
        {
            return BuildErrorUrl(validatedReturnUrl, "user_not_found");
        }

        (string subject, IEnumerable<Claim> claims) = identityResult.Value;
        TokenResponse token = await tokenService
            .IssueAsync(subject, claims, tenant: null, cancellationToken)
            .ConfigureAwait(false);
        await identityService
            .StoreRefreshTokenAsync(subject, token.RefreshToken, token.RefreshTokenExpiresAt, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await sessionService.CreateSessionAsync(
                subject,
                Sha256Short(token.RefreshToken),
                ip,
                userAgent,
                token.RefreshTokenExpiresAt,
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Mirrors password sign-in: session tracking is non-critical.
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Failed to create session for external sign-in of user {UserId}", subject);
            }
        }

        await securityAudit.LoginSucceededAsync(
                userId: subject,
                userName: claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value ?? email,
                clientId: string.Empty,
                ip: ip,
                userAgent: userAgent,
                ct: cancellationToken)
            .ConfigureAwait(false);

        return BuildSuccessUrl(validatedReturnUrl, token);
    }

    public static string BuildErrorUrl(string validatedReturnUrl, string errorCode) =>
        $"{validatedReturnUrl}#error={Uri.EscapeDataString(errorCode)}";

    private static string BuildSuccessUrl(string validatedReturnUrl, TokenResponse token)
    {
        StringBuilder url = new(validatedReturnUrl);
        url.Append("#accessToken=").Append(Uri.EscapeDataString(token.AccessToken));
        url.Append("&refreshToken=").Append(Uri.EscapeDataString(token.RefreshToken));
        url.Append("&accessTokenExpiresAt=").Append(Uri.EscapeDataString(
            token.AccessTokenExpiresAt.ToString("o", CultureInfo.InvariantCulture)));
        url.Append("&refreshTokenExpiresAt=").Append(Uri.EscapeDataString(
            token.RefreshTokenExpiresAt.ToString("o", CultureInfo.InvariantCulture)));
        return url.ToString();
    }

    private static string Sha256Short(string value)
    {
        byte[] hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash.AsSpan(0, 8));
    }
}
