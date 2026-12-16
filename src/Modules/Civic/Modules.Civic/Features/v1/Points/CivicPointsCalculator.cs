using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Candidates;
using FSH.Modules.Civic.Features.v1.Profiles;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Points;

/// <summary>
/// Derives the referral point value and every user's balance. Nothing is
/// snapshotted: changing the referral value immediately rescales earned
/// points and therefore CandidateVote weights. A Registered user also holds
/// <see cref="BasePoints"/> granted on completing registration.
/// </summary>
internal static class CivicPointsCalculator
{
    public const int BasePoints = 5;

    public static async Task<int> GetReferralPointValueAsync(
        CivicDbContext dbContext,
        CancellationToken cancellationToken)
    {
        (_, int value) = await GetReferralSnapshotAsync(dbContext, cancellationToken)
            .ConfigureAwait(false);
        return value;
    }

    /// <summary>
    /// Vote count and derived referral value from a single aggregate query.
    /// Callers that also display the vote count (e.g. MyPoints) must use this
    /// instead of counting a second time.
    /// </summary>
    internal static async Task<(int VoteCount, int Value)> GetReferralSnapshotAsync(
        CivicDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var snapshot = await dbContext.ReferralPointVotes
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Sum = g.Sum(v => (double)v.Value),
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null || snapshot.Count == 0)
        {
            return (0, ReferralPointVote.MinimumValue);
        }

        double average = snapshot.Sum / snapshot.Count;
        return (snapshot.Count, ComputeReferralValue(snapshot.Count, average));
    }

    /// <summary>Pure rounding rule, exposed for unit tests.</summary>
    internal static int ComputeReferralValue(int voteCount, double average)
    {
        if (voteCount <= ReferralPointVote.VoteThreshold)
        {
            return ReferralPointVote.MinimumValue;
        }

        int rounded = (int)Math.Round(average, MidpointRounding.AwayFromZero);
        return Math.Clamp(rounded, ReferralPointVote.MinimumValue, ReferralPointVote.MaximumValue);
    }

    public static async Task<int> GetReferralCountAsync(
        CivicDbContext dbContext,
        ICivicProfileIntIdResolver profileResolver,
        Guid userId,
        CancellationToken cancellationToken)
    {
        int? userIntId = await profileResolver
            .ResolveAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        return userIntId is null
            ? 0
            : await CountReferralsAsync(dbContext, userIntId.Value, cancellationToken)
                .ConfigureAwait(false);
    }

    private static Task<int> CountReferralsAsync(
        CivicDbContext dbContext,
        int userIntId,
        CancellationToken cancellationToken) =>
        dbContext.Referrals.CountAsync(r => r.ReferrerUserIntId == userIntId, cancellationToken);

    /// <summary>Referral-derived points only (excludes Base points).</summary>
    public static async Task<int> GetEarnedPointsAsync(
        CivicDbContext dbContext,
        ICivicProfileIntIdResolver profileResolver,
        Guid userId,
        CancellationToken cancellationToken)
    {
        int value = await GetReferralPointValueAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int referrals = await GetReferralCountAsync(dbContext, profileResolver, userId, cancellationToken).ConfigureAwait(false);
        return referrals * value;
    }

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
        CancellationToken cancellationToken)
    {
        CivicUserProfile? profile = await profileResolver
            .LoadProfileAsync(userId, cancellationToken)
            .ConfigureAwait(false);

        int? userIntId = profile?.Id;
        int basePoints = profile is { IsRegistrationComplete: true } ? BasePoints : 0;

        (int voteCount, int value) = await GetReferralSnapshotAsync(dbContext, cancellationToken)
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
