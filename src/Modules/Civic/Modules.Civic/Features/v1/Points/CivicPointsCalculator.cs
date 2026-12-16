using System.Globalization;
using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Candidates;
using FSH.Modules.Civic.Features.v1.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Features.v1.Points;

/// <summary>
/// Derives the referral point value and every user's balance. The rounded
/// average referral value is stored in CivicSettings under
/// <see cref="CivicSetting.ReferralAverageValueKey"/> and refreshed once a
/// day by a Hangfire job; readers parse it defensively (missing, malformed,
/// or out-of-range values fall back to the clamped minimum with a warning)
/// and never recalculate it themselves. The vote count is always counted
/// live. A Registered user also holds <see cref="BasePoints"/> granted on
/// completing registration.
/// </summary>
internal static class CivicPointsCalculator
{
    public const int BasePoints = 5;

    /// <summary>
    /// The current referral point value as stored in CivicSettings by the
    /// daily job (already threshold-gated, rounded, and clamped there).
    /// Missing or malformed values fall back to the minimum with a warning;
    /// this reader never recalculates or writes.
    /// </summary>
    public static async Task<int> GetReferralPointValueAsync(
        CivicDbContext dbContext,
        CancellationToken cancellationToken,
        ILogger? logger = null)
    {
        string? raw = await dbContext.CivicSettings
            .AsNoTracking()
            .Where(s => s.Key == CivicSetting.ReferralAverageValueKey)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (raw is null)
        {
            logger?.LogWarning(
                "[Civic] referral average setting {Key} is missing or empty; using {Default}.",
                CivicSetting.ReferralAverageValueKey,
                ReferralPointVote.MinimumValue);
            return ReferralPointVote.MinimumValue;
        }

        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            logger?.LogWarning(
                "[Civic] referral average setting {Key} has invalid value {RawValue}; using {Default}.",
                CivicSetting.ReferralAverageValueKey,
                raw,
                ReferralPointVote.MinimumValue);
            return ReferralPointVote.MinimumValue;
        }

        int clamped = Math.Clamp(parsed, ReferralPointVote.MinimumValue, ReferralPointVote.MaximumValue);
        if (clamped != parsed)
        {
            logger?.LogWarning(
                "[Civic] referral average setting {Key} value {RawValue} is out of range; clamped to {Clamped}.",
                CivicSetting.ReferralAverageValueKey,
                parsed,
                clamped);
        }

        return clamped;
    }

    /// <summary>
    /// Live vote count together with the current referral point value. The
    /// value is the daily-stored one (already threshold-gated and clamped by
    /// <see cref="RecalculateStoredAverageAsync"/>); only the count is live.
    /// Callers that also display the vote count (e.g. MyPoints) must use this
    /// instead of counting a second time.
    /// </summary>
    internal static async Task<(int VoteCount, int Value)> GetReferralSnapshotAsync(
        CivicDbContext dbContext,
        CancellationToken cancellationToken,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        int voteCount = await dbContext.ReferralPointVotes
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);
        int value = await GetReferralPointValueAsync(dbContext, cancellationToken, logger)
            .ConfigureAwait(false);

        return (voteCount, value);
    }

    /// <summary>
    /// Daily refresh driven by the Hangfire job: aggregates the referral
    /// votes, rounds the average to an int, clamps it to the valid range,
    /// and upserts it as a string under
    /// <see cref="CivicSetting.ReferralAverageValueKey"/>. Returns the
    /// stored average.
    /// </summary>
    internal static async Task<int> RecalculateStoredAverageAsync(
        CivicDbContext dbContext,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var aggregate = await dbContext.ReferralPointVotes
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Sum = g.Sum(v => (double)v.Value),
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        int voteCount = aggregate?.Count ?? 0;
        int roundedAverage = voteCount == 0
            ? ReferralPointVote.MinimumValue
            : (int)Math.Round(aggregate!.Sum / voteCount, MidpointRounding.AwayFromZero);

        // The threshold gate lives here, at write time: readers take the
        // stored value as-is, so every surface (MyPoints, candidate
        // support, public profiles) agrees between daily recalculations.
        int average = ComputeReferralValue(voteCount, roundedAverage);

        string stored = average.ToString(CultureInfo.InvariantCulture);
        CivicSetting? setting = await dbContext.CivicSettings
            .FirstOrDefaultAsync(s => s.Key == CivicSetting.ReferralAverageValueKey, cancellationToken)
            .ConfigureAwait(false);

        if (setting is null)
        {
            dbContext.CivicSettings.Add(
                CivicSetting.Create(CivicSetting.ReferralAverageValueKey, stored));
        }
        else
        {
            setting.SetValue(stored);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (logger is not null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "[Civic] stored referral average {Average} from {VoteCount} vote(s).",
                average,
                aggregate?.Count ?? 0);
        }

        return average;
    }

    /// <summary>
    /// Pure threshold/clamp rule, exposed for unit tests. The stored average
    /// is already a rounded int (see <see cref="RecalculateStoredAverageAsync"/>),
    /// so no rounding happens here.
    /// </summary>
    internal static int ComputeReferralValue(int voteCount, int average)
    {
        if (voteCount <= ReferralPointVote.VoteThreshold)
        {
            return ReferralPointVote.MinimumValue;
        }

        return Math.Clamp(average, ReferralPointVote.MinimumValue, ReferralPointVote.MaximumValue);
    }

    private static Task<int> CountReferralsAsync(
        CivicDbContext dbContext,
        int userIntId,
        CancellationToken cancellationToken) =>
        dbContext.Referrals.CountAsync(r => r.ReferrerUserIntId == userIntId, cancellationToken);

    /// <summary>Total points a voter brings to a candidate: Base points plus earned referral points.</summary>
    public static async Task<int> GetTotalPointsForVoterAsync(
        CivicDbContext dbContext,
        int voterUserIntId,
        int referralPointValue,
        CancellationToken cancellationToken)
    {
        int referrals = await CountReferralsAsync(dbContext, voterUserIntId, cancellationToken)
            .ConfigureAwait(false);
        return BasePoints + (referrals * referralPointValue);
    }

    public static async Task<MyPointsDto> BuildMyPointsAsync(
        CivicDbContext dbContext,
        ICivicProfileIntIdResolver profileResolver,
        Guid userId,
        CancellationToken cancellationToken,
        ILogger? logger = null)
    {
        CivicUserProfile? profile = await profileResolver
            .LoadProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        int? userIntId = profile?.Id;
        int basePoints = profile is { IsRegistrationComplete: true } ? BasePoints : 0;

        (int voteCount, int value) = await GetReferralSnapshotAsync(dbContext, cancellationToken, logger)
            .ConfigureAwait(false);
        int referralCount = userIntId is null
            ? 0
            : await CountReferralsAsync(dbContext, userIntId.Value, cancellationToken)
                .ConfigureAwait(false);
        int? myReferralVote = userIntId is null
            ? null
            : await dbContext.ReferralPointVotes
                .Where(v => v.UserIntId == userIntId.Value)
                .Select(v => (int?)v.Value)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

        // Only the current election's vote commits the balance. Retired
        // election rows stay for retrospection and never lock points again;
        // a withdrawn/deleted candidate's row is retained but released.
        ElectionDefinition? currentElection = CivicElections.CurrentAt(DateTimeOffset.UtcNow);
        Guid? candidateId = null;
        string? candidateName = null;
        bool candidateVoteReleased = false;
        bool candidateVoteIsPublic = false;

        if (userIntId is not null && currentElection is not null)
        {
            var existingVote = await dbContext.CandidateVotes
                .AsNoTracking()
                .Where(v => v.ElectionId == currentElection.Id && v.UserIntId == userIntId.Value)
                .Select(v => new { v.CandidateId, v.IsPublic })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            candidateId = existingVote?.CandidateId;
            candidateVoteIsPublic = existingVote?.IsPublic ?? false;

            if (candidateId is { } votedCandidateId)
            {
                var candidate = await dbContext.Candidates
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(c => c.Id == votedCandidateId)
                    .Select(c => new { c.FullName, c.IsActive, c.IsDeleted, c.ElectionId })
                    .FirstOrDefaultAsync(cancellationToken)
                    .ConfigureAwait(false);

                candidateName = candidate?.FullName;
                bool counted = candidate is not null
                    && candidate.IsActive
                    && !candidate.IsDeleted
                    && string.Equals(candidate.ElectionId, currentElection.Id, StringComparison.Ordinal);
                candidateVoteReleased = !counted;
            }
        }

        int earned = referralCount * value;
        int balance = candidateId is not null && !candidateVoteReleased ? 0 : basePoints + earned;

        return new MyPointsDto(
            balance,
            basePoints,
            earned,
            referralCount,
            value,
            voteCount,
            myReferralVote,
            candidateId,
            candidateName,
            candidateVoteReleased,
            candidateVoteIsPublic);
    }
}
