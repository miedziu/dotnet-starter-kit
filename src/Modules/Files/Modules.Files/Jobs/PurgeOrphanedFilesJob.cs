using FSH.Framework.Persistence;
using FSH.Framework.Storage.Services;
using FSH.Modules.Files.Contracts.v1.DTOs;
using FSH.Modules.Files.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Files.Jobs;

/// <summary>
/// Hourly purge of FileAsset rows stuck in PendingUpload past their UploadDeadline.
/// Best-effort removal of any bytes that did make it to storage. No quota effect — those bytes were
/// never debited.
/// </summary>
public sealed class PurgeOrphanedFilesJob(
    IServiceScopeFactory scopeFactory,
    IStorageService storage,
    ILogger<PurgeOrphanedFilesJob> logger)
{
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = [30, 120, 600])]
    public async Task RunAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;

        int total = await PurgeAsync(now, ct).ConfigureAwait(false);

        if (total > 0 && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Purged {Total} orphaned file assets",
                total);
        }
    }

    private async Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FilesDbContext>();

            // Only the soft-delete filter is lifted; the filter stays on.
            var orphans = await db.FileAssets
                .IgnoreQueryFilters([QueryFilters.SoftDelete])
                .Where(f => f.Status == FileAssetStatus.PendingUpload
                            && f.UploadDeadline != null
                            && f.UploadDeadline < now)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (orphans.Count == 0)
            {
                return 0;
            }

            foreach (var f in orphans)
            {
                try
                {
                    await storage.RemoveAsync(f.StorageKey, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Failed to remove orphan storage object {Key}",
                        f.StorageKey);
                }
            }

            // Hard delete (the row never reached Available, so soft-delete doesn't apply). FileAsset is
            // ISoftDeletable, so Remove() would become UPDATE IsDeleted=true — the bulk ExecuteDelete
            // bypasses the interceptor instead.
            var ids = orphans.Select(f => f.Id).ToList();
            await db.FileAssets
                .IgnoreQueryFilters([QueryFilters.SoftDelete])
                .Where(f => ids.Contains(f.Id))
                .ExecuteDeleteAsync(cancellationToken)
                .ConfigureAwait(false);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Purged {Count} orphaned file assets",
                    orphans.Count);
            }

            return orphans.Count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Orphaned file purge failed");
            return 0;
        }
    }
}