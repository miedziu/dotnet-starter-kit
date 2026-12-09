using FSH.Modules.Civic.Contracts.Dtos;
using FSH.Modules.Civic.Data;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Features.v1.Points;

/// <summary>
/// Derives the referral point value and every user's balance. Nothing is
/// snapshotted: changing the referral value immediately rescales earned points
/// and therefore representative vote weights.
/// </summary>
internal static class CivicPointsCalculator
{
    public static async Task<int> GetReferralPointValueAsync(
        CivicDbContext dbContext,
        CancellationToken cancellationToken)
    {
        int voteCount = await dbContext.ReferralPointVotes
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);

        if (voteCount <= ReferralPointVote.VoteThreshold)
        {
            return ReferralPointVote.MinimumValue;
        }

        double average = await dbContext.ReferralPointVotes
            .Select(v => (double)v.Value)
            .AverageAsync(cancellationToken)
            .ConfigureAwait(false);

        return ComputeReferralValue(voteCount, average);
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

    public static Task<int> GetReferralCountAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken) =>
        dbContext.Referrals.CountAsync(r => r.ReferrerUserId == userId, cancellationToken);

    public static async Task<int> GetEarnedPointsAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        int value = await GetReferralPointValueAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int referrals = await GetReferralCountAsync(dbContext, userId, cancellationToken).ConfigureAwait(false);
        return referrals * value;
    }

    public static async Task<MyPointsDto> BuildMyPointsAsync(
        CivicDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        int value = await GetReferralPointValueAsync(dbContext, cancellationToken).ConfigureAwait(false);
        int referralCount = await GetReferralCountAsync(dbContext, userId, cancellationToken).ConfigureAwait(false);
        int voteCount = await dbContext.ReferralPointVotes
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);
        int? myReferralVote = await dbContext.ReferralPointVotes
            .Where(v => v.UserId == userId)
            .Select(v => (int?)v.Value)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        Guid? representativeId = await dbContext.RepresentativeVotes
            .Where(v => v.UserId == userId)
            .Select(v => (Guid?)v.RepresentativeId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        string? representativeName = null;
        if (representativeId is { } repId)
        {
            representativeName = await dbContext.Representatives
                .AsNoTracking()
                .Where(r => r.Id == repId)
                .Select(r => r.FullName)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        int earned = referralCount * value;
        int balance = representativeId is null ? earned : 0;

        return new MyPointsDto(
            balance,
            referralCount,
            value,
            voteCount,
            myReferralVote,
            representativeId,
            representativeName);
    }
}
