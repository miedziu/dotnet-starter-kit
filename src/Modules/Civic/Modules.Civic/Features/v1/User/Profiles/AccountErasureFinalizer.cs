using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Chats;
using FSH.Modules.Identity.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Completes due erasures (ADR-0008): erases the Identity personal data, then
/// in one Civic transaction deletes the user's votes and candidacy, re-attributes
/// surviving content (proposals, sentiment votes/notes about others, referrals)
/// to a fresh random tombstone profile, removes the user's chat messages, and
/// deletes the original profile row. Identity goes first so a failure there
/// leaves the pending profile in place for the next run; the Identity erase is
/// idempotent, so a later Civic failure is also safe to retry.
/// </summary>
public sealed class AccountErasureFinalizer(
    CivicDbContext dbContext,
    ICivicChatStore chatStore,
    IUserIntIdResolver identityIntIds,
    IUserProfileService identityProfiles,
    ILogger<AccountErasureFinalizer> logger)
{
    public async Task<int> FinalizeDueAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        var dueIds = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => p.DeletionRequestedAtUtc != null
                && !p.IsErasedTombstone
                && p.DeletionRequestedAtUtc.Value.AddDays(CivicUserProfile.ErasureGraceDays) <= utcNow)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var finalized = 0;
        foreach (int profileId in dueIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (await FinalizeOneAsync(profileId, utcNow, cancellationToken).ConfigureAwait(false))
                {
                    finalized++;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Account erasure finalisation failed for profile {ProfileId}; will retry on the next run.",
                    profileId);
            }
        }

        return finalized;
    }

    private async Task<bool> FinalizeOneAsync(int oldProfileId, DateTime utcNow, CancellationToken cancellationToken)
    {
        Guid identityUserId = Guid.Empty;
        try
        {
            identityUserId = await identityIntIds
                .GetGuidAsync(oldProfileId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                ex,
                "No Identity user found for profile {ProfileId}; erasing the Civic side only.",
                oldProfileId);
        }

        int tombstoneId = await AllocateTombstoneIdAsync(cancellationToken).ConfigureAwait(false);

        if (identityUserId != Guid.Empty)
        {
            await identityProfiles.ErasePersonalDataAsync(
                    identityUserId.ToString(),
                    $"usuniety-{tombstoneId}@usuniety.invalid",
                    cancellationToken)
                .ConfigureAwait(false);
        }

        chatStore.RemoveUserMessages(oldProfileId);

        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        dbContext.UserProfiles.Add(CivicUserProfile.CreateErasedTombstone(tombstoneId, utcNow));
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var ownCandidateIds = await dbContext.Candidates
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(c => c.UserIntId == oldProfileId)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // The user's own candidacy disappears entirely, with everything cast on it.
        await dbContext.CandidateVotes
            .Where(v => v.UserIntId == oldProfileId || ownCandidateIds.Contains(v.CandidateId))
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.CandidateSentimentVotes
            .Where(v => ownCandidateIds.Contains(v.CandidateId))
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.CandidateTags
            .Where(t => ownCandidateIds.Contains(t.CandidateId))
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.Candidates
            .Where(c => c.UserIntId == oldProfileId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        // Ordinary votes are deleted; totals are derived, so counters follow.
        await dbContext.ProposalVotes
            .Where(v => v.UserIntId == oldProfileId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.ProposalApprovals
            .Where(v => v.UserIntId == oldProfileId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        await dbContext.ReferralPointVotes
            .Where(v => v.UserIntId == oldProfileId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        // Surviving content moves to the tombstone.
        await dbContext.Proposals
            .Where(p => p.AuthorUserIntId == oldProfileId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.AuthorUserIntId, tombstoneId), cancellationToken)
            .ConfigureAwait(false);
        await dbContext.CandidateSentimentVotes
            .Where(v => v.UserIntId == oldProfileId)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.UserIntId, tombstoneId), cancellationToken)
            .ConfigureAwait(false);
        await dbContext.Referrals
            .Where(r => r.ReferrerUserIntId == oldProfileId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ReferrerUserIntId, tombstoneId), cancellationToken)
            .ConfigureAwait(false);
        await dbContext.Referrals
            .Where(r => r.NewReferredUserIntId == oldProfileId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.NewReferredUserIntId, tombstoneId), cancellationToken)
            .ConfigureAwait(false);

        await dbContext.UserProfiles
            .Where(p => p.Id == oldProfileId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        // Pseudonymous audit trail (ADR-0008): proves the erasure without naming the person.
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Account erasure finalized: tombstone {TombstoneId} created, {CandidacyCount} candidacy(ies) removed.",
                tombstoneId,
                ownCandidateIds.Count);
        }
        return true;
    }

    private async Task<int> AllocateTombstoneIdAsync(CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 16; attempt++)
        {
            // Random far-out ids: unlinkable to the erased person's sequential id.
            int candidate = RandomNumberGenerator.GetInt32(1_000_000_000, int.MaxValue);
            bool exists = await dbContext.UserProfiles
                .AsNoTracking()
                .AnyAsync(p => p.Id == candidate, cancellationToken)
                .ConfigureAwait(false);
            if (!exists)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Could not allocate a tombstone profile id.");
    }
}

/// <summary>Daily Hangfire job driving <see cref="AccountErasureFinalizer"/>.</summary>
public sealed class AccountErasureJob(
    AccountErasureFinalizer finalizer,
    ILogger<AccountErasureJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            int finalized = await finalizer
                .FinalizeDueAsync(DateTime.UtcNow, cancellationToken)
                .ConfigureAwait(false);
            if (finalized > 0 && logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Account erasure job finalized {Count} account(s).", finalized);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Account erasure job failed; pending erasures are retried on the next run.");
        }
    }
}
