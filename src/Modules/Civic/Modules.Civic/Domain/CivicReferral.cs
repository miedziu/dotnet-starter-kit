using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A one-level referral: <see cref="ReferredUserId"/> was invited by
/// <see cref="ReferrerUserId"/>. Only the referrer earns points, and referrals
/// never recurse.
/// </summary>
public sealed class CivicReferral : BaseEntity<Guid>, IGlobalEntity
{
    public Guid ReferrerUserId { get; private set; }

    public Guid ReferredUserId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    private CivicReferral() { }

    public static CivicReferral Create(Guid referrerUserId, Guid referredUserId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(referrerUserId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(referredUserId, Guid.Empty);

        return new CivicReferral
        {
            Id = Guid.CreateVersion7(),
            ReferrerUserId = referrerUserId,
            ReferredUserId = referredUserId,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }
}
