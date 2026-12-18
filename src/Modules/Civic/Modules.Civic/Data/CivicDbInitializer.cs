using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace FSH.Modules.Civic.Data;

public sealed class CivicDbInitializer(
    CivicDbContext dbContext,
    IUserService userService,
    IUserIntIdResolver identityIntIds,
    ILogger<CivicDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            logger.LogInformation("[Civic] applied migrations");
        }
    }

    /// <summary>
    /// Seeds the 41 electoral districts and the TERC reference data. This is
    /// platform-wide data, not tenant data, so the first pass wins and later
    /// per-tenant passes no-op. Also seeds a Civic profile at reputation 127
    /// for each Admin-role Identity user, so moderator powers come from the
    /// stored value itself — reputation logic never branches on isAdmin.
    /// </summary>
    private const int AdminProfileSeedAttempts = 5;

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await CivicSeedData.SeedAsync(dbContext, logger, cancellationToken).ConfigureAwait(false);
        await SeedAdminProfilesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedAdminProfilesAsync(CancellationToken cancellationToken)
    {
        List<UserDto> users = await userService.GetListAsync(cancellationToken).ConfigureAwait(false);

        foreach (UserDto user in users)
        {
            if (!Guid.TryParse(user.Id, out Guid userId))
            {
                continue;
            }

            int userIntId = await identityIntIds
                .GetIntIdAsync(user.Id, cancellationToken)
                .ConfigureAwait(false);

            List<UserRoleDto> roles = await userService
                .GetUserRolesAsync(user.Id, cancellationToken)
                .ConfigureAwait(false);
            if (!roles.Any(r => string.Equals(r.RoleName, RoleConstants.Admin, StringComparison.Ordinal)))
            {
                continue;
            }

            bool exists = await dbContext.UserProfiles
                .AsNoTracking()
                .AnyAsync(p => p.Id == userIntId, cancellationToken)
                .ConfigureAwait(false);
            if (exists)
            {
                continue;
            }

            var commune = await dbContext.Communes
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .Select(c => new { c.Id, c.DistrictCode })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            if (commune is null)
            {
                logger.LogWarning("[Civic] no territory rows to seed an admin profile into; skipping admin profile seed.");
                return;
            }

            List<int> communeCities = await dbContext.Cities
                .AsNoTracking()
                .Where(city => city.CommuneCode == commune.Id)
                .OrderBy(city => city.Id)
                .Select(city => city.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            int? adminCityCode = communeCities.Count == 1 ? communeCities[0] : null;

            District? district = await dbContext.Districts
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == commune.DistrictCode, cancellationToken)
                .ConfigureAwait(false);
            if (district is null)
            {
                continue;
            }

            for (int attempt = 1; attempt <= AdminProfileSeedAttempts; attempt++)
            {
                string handle = await UniqueAdminHandleAsync(cancellationToken).ConfigureAwait(false);
                var profile = CivicUserProfile.StartRegistration(
                    userIntId,
                    $"seed-{userId:N}",
                    DateTime.UtcNow.AddYears(10));
                profile.SetTerritory(
                    district.VoivodeshipCode,
                    district.Id,
                    commune.Id,
                    adminCityCode,
                    district.ElectoralDistrictId);
                profile.CompleteRegistration(handle, "Platform", "Administrator");
                profile.SetReputation(CivicUserProfile.MaximumReputation);

                dbContext.UserProfiles.Add(profile);
                try
                {
                    await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
                {
                    // Two tenant provisioning jobs can seed their admins at the same
                    // time; the global profile table is shared, so both may pick the
                    // same handle. Drop the rejected entity, then either skip (the same
                    // admin was seeded concurrently) or retry with the next free handle.
                    dbContext.Entry(profile).State = EntityState.Detached;
                    bool alreadySeeded = await dbContext.UserProfiles
                        .AsNoTracking()
                        .AnyAsync(p => p.Id == userIntId, cancellationToken)
                        .ConfigureAwait(false);
                    if (alreadySeeded)
                    {
                        break;
                    }

                    if (attempt == AdminProfileSeedAttempts)
                    {
                        throw;
                    }

                    continue;
                }

                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("[Civic] seeded admin civic profile {UserId}", userId);
                }

                break;
            }
        }
    }

    private async Task<string> UniqueAdminHandleAsync(CancellationToken cancellationToken)
    {
        string handle = "admin";
        int suffix = 1;
        while (await dbContext.UserProfiles
                   .AsNoTracking()
                   .AnyAsync(p => p.UserName != null && EF.Functions.ILike(p.UserName, handle), cancellationToken)
                   .ConfigureAwait(false))
        {
            suffix++;
            handle = $"admin{suffix}";
        }

        return handle;
    }
}
