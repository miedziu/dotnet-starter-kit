using System.Net;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Maps the external Guid user id (JWT subject, DTOs) to the profile's internal
/// <see cref="CivicUserProfile.IntId"/> used by Civic-internal references.
/// A signed-in user without a Civic profile has no internal id. The required
/// variant additionally demands a completed registration (a Registered user).
/// </summary>
internal static class CivicProfileIntIdResolver
{
    public static async Task<int?> ResolveAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (userId == Guid.Empty)
        {
            return null;
        }

        return await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => p.Id == userId)
            .Select(p => (int?)p.IntId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public static async Task<CivicUserProfile?> LoadProfileAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (userId == Guid.Empty)
        {
            return null;
        }

        return await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Full tracked profile for mutations (address change, reputation adjustment).</summary>
    public static async Task<CivicUserProfile?> LoadTrackedProfileAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (userId == Guid.Empty)
        {
            return null;
        }

        return await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.Id == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    public static async Task<int> ResolveRequiredAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        int? intId = userId == Guid.Empty
            ? null
            : await dbContext.UserProfiles
                .AsNoTracking()
                .Where(p => p.Id == userId && p.IsRegistrationComplete)
                .Select(p => (int?)p.IntId)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

        return intId ?? throw new CustomException(
            "Complete registration before continuing.",
            (IEnumerable<string>?)null,
            HttpStatusCode.BadRequest);
    }
}
