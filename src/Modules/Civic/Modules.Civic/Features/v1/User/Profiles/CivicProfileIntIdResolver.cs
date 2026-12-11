using FSH.Framework.Core.Exceptions;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using System.Net;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Maps the external Guid user id (JWT subject, DTOs) to the profile's
/// internal integer PK. The profile stores no Guid at all, so the Guid is
/// first resolved to the Identity IntId through the Identity contract; a
/// signed-in user without a Civic profile has no internal id. The required
/// variant additionally demands a completed registration (a Registered user).
/// Guid→IntId mappings are cached in HybridCache (short TTL): the mapping
/// is immutable while the user exists, and the TTL bounds staleness after
/// the Identity user is deleted. Misses are not cached.
/// </summary>
public interface ICivicProfileIntIdResolver
{
    Task<int?> ResolveAsync(Guid userId, CancellationToken cancellationToken);

    Task<CivicUserProfile?> LoadProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<CivicUserProfile?> LoadTrackedProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<int> ResolveRequiredAsync(Guid userId, CancellationToken cancellationToken);
}

internal sealed class CivicProfileIntIdResolver(
    CivicDbContext dbContext,
    IUserIntIdResolver identityIntIds,
    HybridCache cache) : ICivicProfileIntIdResolver
{
    private static readonly HybridCacheEntryOptions IntIdEntryOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(60),
        LocalCacheExpiration = TimeSpan.FromMinutes(2),
        Flags = HybridCacheEntryFlags.DisableCompression,
    };
    public async Task<int?> ResolveAsync(Guid userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        int? intId = await ResolveIdentityIntIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (intId is null)
        {
            return null;
        }

        return await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => p.Id == intId.Value)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<CivicUserProfile?> LoadProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        int? intId = await ResolveIdentityIntIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (intId is null)
        {
            return null;
        }

        return await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == intId.Value, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Full tracked profile for mutations (address change, reputation adjustment).</summary>
    public async Task<CivicUserProfile?> LoadTrackedProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        int? intId = await ResolveIdentityIntIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (intId is null)
        {
            return null;
        }

        return await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.Id == intId.Value, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<int> ResolveRequiredAsync(Guid userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        int? identityIntId = await ResolveIdentityIntIdAsync(userId, cancellationToken).ConfigureAwait(false);
        int? intId = identityIntId is null
            ? null
            : await dbContext.UserProfiles
                .AsNoTracking()
                .Where(p => p.Id == identityIntId.Value && p.IsRegistrationComplete)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

        return intId ?? throw new CustomException(
            "Complete registration before continuing.",
            (IEnumerable<string>?)null,
            HttpStatusCode.BadRequest);
    }

    private async Task<int?> ResolveIdentityIntIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            return null;
        }

        string key = CivicCacheKeys.UserIntId(userId);

        try
        {
            return await cache.GetOrCreateAsync(
                    key,
                    async ct => await identityIntIds
                        .GetIntIdAsync(userId.ToString(), ct)
                        .ConfigureAwait(false),
                    options: IntIdEntryOptions,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (NotFoundException)
        {
            return null;
        }
    }
}
