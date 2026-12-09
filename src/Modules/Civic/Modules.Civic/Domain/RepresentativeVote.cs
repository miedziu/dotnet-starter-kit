using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A user's single representative vote. One row per user (keyed by the voter's
/// internal <see cref="CivicUserProfile.IntId"/>) - casting again moves the
/// vote (and with it the whole current balance); withdrawing deletes it.
/// The weight is never stored: it is derived from the voter's referral count
/// and the current referral point value, so changing that value rescales every
/// vote consistently.
/// </summary>
public sealed class RepresentativeVote : IGlobalEntity
{
    public int UserIntId { get; private set; }

    public Guid RepresentativeId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private RepresentativeVote() { }

    public static RepresentativeVote Cast(int userIntId, Guid representativeId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);
        ArgumentOutOfRangeException.ThrowIfEqual(representativeId, Guid.Empty);

        return new RepresentativeVote
        {
            UserIntId = userIntId,
            RepresentativeId = representativeId,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    public void MoveTo(Guid representativeId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(representativeId, Guid.Empty);
        RepresentativeId = representativeId;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
