using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Profiles;

namespace FSH.Modules.Civic.Features.v1.Registration;

/// <summary>
/// Shared guard for registration steps 2 and 3: resolves the signed-in user's
/// civic profile and verifies the opaque <c>X-Registration-Token</c> against it.
/// </summary>
internal static class RegistrationGuard
{
    public static async Task<CivicUserProfile> LoadAsync(
        ICivicProfileIntIdResolver profileResolver,
        ICurrentUser currentUser,
        string registrationToken,
        CancellationToken cancellationToken)
    {
        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedException("Rejestracja wymaga zalogowanego konta.");
        }

        CivicUserProfile profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Rejestracja nie została rozpoczęta dla tego konta.");

        if (!profile.IsTokenValid(registrationToken, DateTime.UtcNow))
        {
            throw new UnauthorizedException("Token rejestracji jest nieprawidłowy lub wygasł.");
        }

        return profile;
    }
}
