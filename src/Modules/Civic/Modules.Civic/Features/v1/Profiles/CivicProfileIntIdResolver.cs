using System.Net;
using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Maps the external Guid user id (JWT subject, DTOs) to the profile's internal
/// <see cref="Domain.CivicUserProfile.IntId"/> used by Civic-internal references.
/// A signed-in user without a Civic profile has no internal id.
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

    public static async Task<int> ResolveRequiredAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        int? intId = await ResolveAsync(dbContext, userId, cancellationToken)
            .ConfigureAwait(false);

        return intId ?? throw new CustomException(
            "Complete registration before continuing.",
            (IEnumerable<string>?)null,
            HttpStatusCode.BadRequest);
    }
}
