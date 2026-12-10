using FSH.Framework.Core.Context;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Registration;

/// <summary>
/// Shared guard for registration steps 2 and 3: resolves the signed-in user's
/// civic profile and verifies the opaque <c>X-Registration-Token</c> against it.
/// </summary>
internal static class RegistrationGuard
{
    public static async Task<CivicUserProfile> LoadAsync(
        CivicDbContext dbContext,
        ICurrentUser currentUser,
        string registrationToken,
        CancellationToken cancellationToken)
    {
        Guid userId = currentUser.GetUserId();
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedException("Registration requires a signed-in account.");
        }

        CivicUserProfile profile = await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.Id == userId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Registration has not been started for this account.");

        if (!profile.IsTokenValid(registrationToken, DateTime.UtcNow))
        {
            throw new UnauthorizedException("The registration token is invalid or has expired.");
        }

        return profile;
    }
}
