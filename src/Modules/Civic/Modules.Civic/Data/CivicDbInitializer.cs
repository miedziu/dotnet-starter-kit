using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Identity.Contracts.DTOs;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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
                .Where(c => c.Type <= 3)
                .OrderBy(c => c.Id)
                .Select(c => new { c.Id, c.DistrictCode })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            if (commune is null)
            {
                logger.LogWarning("[Civic] no territory rows to seed an admin profile into; skipping admin profile seed.");
                return;
            }

            District? district = await dbContext.Districts
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == commune.DistrictCode, cancellationToken)
                .ConfigureAwait(false);
            if (district is null)
            {
                continue;
            }

            string handle = await UniqueAdminHandleAsync(cancellationToken).ConfigureAwait(false);
            var profile = CivicUserProfile.StartRegistration(
                userIntId,
                $"seed-{userId:N}",
                DateTime.UtcNow.AddYears(10));
            profile.SetTerritory(district.VoivodeshipCode, district.Id, commune.Id, district.ElectoralDistrictId);
            profile.CompleteRegistration(handle, "Platform", "Administrator");
            profile.SetReputation(CivicUserProfile.MaximumReputation);

            dbContext.UserProfiles.Add(profile);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("[Civic] seeded admin civic profile {UserId}", userId);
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
