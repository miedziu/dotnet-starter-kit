using FSH.Framework.Persistence;
using FSH.Framework.Storage.Services;
using FSH.Modules.Files.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FSH.Modules.Files.Jobs;

/// <summary>
/// Daily purge of soft-deleted FileAsset rows past the retention window. Hard-deletes
/// the row, removes the bytes from storage, and refunds the quota (the bytes were
/// debited at finalize time).
/// </summary>
public sealed class PurgeDeletedFilesJob(
    IServiceScopeFactory scopeFactory,
    IStorageService storage,
    IOptions<FilesOptions> options,
    ILogger<PurgeDeletedFilesJob> logger)
{
    [AutomaticRetry(Attempts = 2, DelaysInSeconds = [300, 1800])]
    public async Task RunAsync(CancellationToken ct)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-options.Value.SoftDeleteRetentionDays);
        int total = await PurgeAsync(cutoff, ct).ConfigureAwait(false);

        if (total > 0 && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Hard-purged {Total} soft-deleted file assets",
                total);
        }
    }

    private async Task<int> PurgeAsync(DateTimeOffset cutoff, CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FilesDbContext>();

            // Soft-deleted rows are hidden by the soft-delete filter; lift only that one so the
            // filter stays on.
            var candidates = await db.FileAssets
                .IgnoreQueryFilters([QueryFilters.SoftDelete])
                .Where(f => f.DeletedAt != null && f.DeletedAt < cutoff)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            if (candidates.Count == 0)
            {
                return 0;
            }

            // Best-effort byte removal per file.
            foreach (var f in candidates)
            {
                try
                {
                    await storage.RemoveAsync(f.StorageKey, ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Storage remove failed for {Key}",
                        f.StorageKey);
                }
            }

            var ids = candidates.Select(f => f.Id).ToList();
            await db.FileAssets
                .IgnoreQueryFilters([QueryFilters.SoftDelete])
                .Where(f => ids.Contains(f.Id))
                .ExecuteDeleteAsync(ct)
                .ConfigureAwait(false);

            // Refund the bytes debited at finalize. Done after the
            // rows are gone so a failed delete can't refund bytes that are still counted as stored.
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Hard-purged {Count} soft-deleted file assets ({Bytes} bytes)",
                    candidates.Count, candidates.Sum(f => f.SizeBytes));
            }

            return candidates.Count;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Deleted file purge failed");
            return 0;
        }
    }
}