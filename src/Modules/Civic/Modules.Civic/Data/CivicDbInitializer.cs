using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Data;

public sealed class CivicDbInitializer(
    CivicDbContext dbContext,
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
    /// per-tenant passes no-op.
    /// </summary>
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await CivicSeedData.SeedAsync(dbContext, logger, cancellationToken).ConfigureAwait(false);
    }
}
