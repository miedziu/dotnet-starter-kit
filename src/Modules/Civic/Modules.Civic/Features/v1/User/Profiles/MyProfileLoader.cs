using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.Services;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Shared step-up loading for the caller's own profile: resolves the signed-in
/// user, loads their tracked profile and re-verifies the password (ADR-0008).
/// </summary>
internal static class MyProfileLoader
{
    public static async Task<(Guid UserId, CivicUserProfile Profile)> LoadTrackedAsync(
        ICurrentUser currentUser,
        ICivicProfileIntIdResolver profileResolver,
        CancellationToken cancellationToken)
    {
        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty || !currentUser.IsAuthenticated())
        {
            throw new UnauthorizedException("Ta operacja wymaga zalogowanego konta.");
        }

        var profile = await profileResolver
            .LoadTrackedProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Nie znaleziono profilu użytkownika.");

        return (userId, profile);
    }

    public static async Task VerifyPasswordAsync(
        IUserPasswordService passwordService,
        Guid userId,
        string password,
        CancellationToken cancellationToken)
    {
        bool ok = await passwordService
            .VerifyPasswordAsync(userId.ToString(), password, cancellationToken)
            .ConfigureAwait(false);
        if (!ok)
        {
            throw new UnauthorizedException("Nieprawidłowe hasło.");
        }
    }
}
