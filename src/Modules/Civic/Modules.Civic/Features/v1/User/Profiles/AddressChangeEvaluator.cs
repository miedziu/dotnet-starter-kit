using FSH.Modules.Civic.Domain;

namespace FSH.Modules.Civic.Features.v1.Profiles;

/// <summary>
/// Pure address-change throttle rules. District-changing moves are counted
/// forever (a byte on the profile): moves 1-3 are immediate, move 4 waits
/// 7 days from the last district-changing move, move 5 waits 14, doubling
/// onwards. Intra-district moves never count, but while a wait is active
/// every address change is blocked.
/// </summary>
internal static class AddressChangeEvaluator
{
    public static TimeSpan WaitDaysForNextChange(byte currentCount)
    {
        int nextOrdinal = currentCount + 1;
        if (nextOrdinal <= 3)
        {
            return TimeSpan.Zero;
        }

        int exponent = nextOrdinal - 4;
        double days = 7d * Math.Pow(2, exponent);
        return TimeSpan.FromDays(Math.Min(days, 36500));
    }

    /// <summary>When the next address change becomes allowed, or null when not blocked.</summary>
    public static DateTime? BlockedUntil(CivicUserProfile profile, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.AddressChangeCount < 3 || profile.LastAddressChangeDateUtc is null)
        {
            return null;
        }

        DateTime until = profile.LastAddressChangeDateUtc.Value + WaitDaysForNextChange(profile.AddressChangeCount);
        return until > utcNow ? until : null;
    }

    public static bool IsBlocked(CivicUserProfile profile, DateTime utcNow) =>
        BlockedUntil(profile, utcNow) is not null;

    /// <summary>
    /// When a negative-reputation user may next create a proposal:
    /// |reputation| days after the latest of registration completion, last
    /// proposal creation and last Admin reputation change. Null when allowed now.
    /// </summary>
    public static DateTime? NextProposalAllowedAt(
        CivicUserProfile profile,
        DateTime? lastProposalCreatedAtUtc,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.Reputation >= 0)
        {
            return null;
        }

        DateTime anchor = profile.RegistrationCompletedAtUtc ?? profile.CreatedAtUtc;
        if (lastProposalCreatedAtUtc is { } lastProposal && lastProposal > anchor)
        {
            anchor = lastProposal;
        }

        if (profile.LastAdminReputationChangeAtUtc is { } adminChange && adminChange > anchor)
        {
            anchor = adminChange;
        }

        DateTime allowedAt = anchor.AddDays(Math.Abs((int)profile.Reputation));
        return allowedAt > utcNow ? allowedAt : null;
    }
}
