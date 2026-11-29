using FSH.Modules.Auditing.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Auditing.Persistence;

/// <summary>
/// Daily Hangfire job that prunes the audit table per
/// <see cref="AuditRetentionOptions"/>. Uses <c>ExecuteDeleteAsync</c> with
/// a bounded batch size so a single run doesn't take a long-held lock on
/// the table — each event-type sweep loops until fewer than batch-size
/// rows are deleted.
/// </summary>
public sealed class AuditRetentionJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AuditRetentionOptions _opts;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuditRetentionJob> _logger;

    public AuditRetentionJob(
        IServiceScopeFactory scopeFactory,
        AuditRetentionOptions opts,
        TimeProvider timeProvider,
        ILogger<AuditRetentionJob> logger)
    {
        _scopeFactory = scopeFactory;
        _opts = opts;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        if (!_opts.Enabled)
        {
            _logger.LogInformation("[Auditing] retention job skipped (Enabled=false).");
            return;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        long total = 0;
        ct.ThrowIfCancellationRequested();
        total += await PurgeTenantAsync(now, ct).ConfigureAwait(false);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("[Auditing] retention job purged {Total} rows.", total);
        }
    }

    private async Task<long> PurgeTenantAsync(DateTime now, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditDbContext>();
            long total = 0;
            total += await SweepAsync(db, AuditEventType.Activity, now.AddDays(-_opts.ActivityRetentionDays), ct).ConfigureAwait(false);
            total += await SweepAsync(db, AuditEventType.EntityChange, now.AddDays(-_opts.EntityChangeRetentionDays), ct).ConfigureAwait(false);
            total += await SweepAsync(db, AuditEventType.Security, now.AddDays(-_opts.SecurityRetentionDays), ct).ConfigureAwait(false);
            total += await SweepAsync(db, AuditEventType.Exception, now.AddDays(-_opts.ExceptionRetentionDays), ct).ConfigureAwait(false);
            return total;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // One tenant's database being unreachable must not keep the other tenants' audit rows around.
            _logger.LogError(ex, "[Auditing] retention purge failed.");
            return 0;
        }
    }

    private async Task<long> SweepAsync(
        AuditDbContext db, AuditEventType eventType, DateTime cutoffUtc, CancellationToken ct)
    {
        long swept = 0;
        var typeId = (int)eventType;
        var batchSize = Math.Max(100, _opts.DeleteBatchSize);

        while (!ct.IsCancellationRequested)
        {
            // Sub-query trick: ExecuteDeleteAsync doesn't support TOP/LIMIT
            // directly, so we filter to a bounded id-set first.
            var deleted = await db.AuditRecords
                .Where(a => a.EventType == typeId
                    && a.OccurredAtUtc < cutoffUtc
                    && db.AuditRecords
                        .Where(b => b.EventType == typeId && b.OccurredAtUtc < cutoffUtc)
                        .OrderBy(b => b.OccurredAtUtc)
                        .Select(b => b.Id)
                        .Take(batchSize)
                        .Contains(a.Id))
                .ExecuteDeleteAsync(ct)
                .ConfigureAwait(false);

            swept += deleted;
            if (deleted < batchSize) break;
        }

        if (swept > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("[Auditing] purged {Count} {EventType} events older than {Cutoff:o}.",
                swept, eventType, cutoffUtc);
        }
        return swept;
    }
}