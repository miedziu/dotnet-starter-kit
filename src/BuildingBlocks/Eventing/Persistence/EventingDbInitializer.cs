using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Framework.Eventing.Persistence;

/// <summary>
/// Migrates the framework eventing schema.
/// </summary>
public sealed partial class EventingDbInitializer(
    EventingDbContext dbContext,
    ILogger<EventingDbInitializer> logger) : IDbInitializer
{

    public async Task MigrateAsync(CancellationToken ct)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(ct).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(ct).ConfigureAwait(false);
            LogMigrated();
        }
    }

    public Task SeedAsync(CancellationToken ct) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "[Eventing] applied database migrations for the eventing schema")]
    private partial void LogMigrated();
}
