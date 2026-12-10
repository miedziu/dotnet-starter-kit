using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A one-level referral: <see cref="NewReferredUserIntId"/> was invited by
/// <see cref="ReferrerUserIntId"/>. Only the referrer user earns points, and referrals
/// never recurse. The pair itself is the key — there is intentionally no
/// surrogate id or timestamp, both int ids reference
/// <see cref="CivicUserProfile.IntId"/> internally.
/// </summary>
public sealed class CivicReferral : IGlobalEntity
{
    public int ReferrerUserIntId { get; private set; }

    public int NewReferredUserIntId { get; private set; }

    private CivicReferral() { }

    public static CivicReferral Create(int referrerUserIntId, int newReferredUserIntId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(referrerUserIntId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(newReferredUserIntId);
        if (referrerUserIntId == newReferredUserIntId)
        {
            throw new ArgumentException(
                "A referral's referrer user and new referred user must differ.",
                nameof(newReferredUserIntId));
        }

        return new CivicReferral
        {
            ReferrerUserIntId = referrerUserIntId,
            NewReferredUserIntId = newReferredUserIntId,
        };
    }
}
