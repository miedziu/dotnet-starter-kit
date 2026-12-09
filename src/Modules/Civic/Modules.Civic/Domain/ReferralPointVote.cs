using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One signed-in user's vote on how many points a referral is worth. The
/// platform value starts at <see cref="MinimumValue"/>; once more than
/// <see cref="VoteThreshold"/> votes exist the value becomes the rounded
/// average, clamped to the 10-20 range.
/// </summary>
public sealed class ReferralPointVote : BaseEntity<Guid>, IGlobalEntity
{
    public const int MinimumValue = 10;
    public const int MaximumValue = 20;
    public const int VoteThreshold = 10;

    public Guid UserId { get; private set; }

    public int Value { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private ReferralPointVote() { }

    public static ReferralPointVote Cast(Guid userId, int value)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfLessThan(value, MinimumValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumValue);

        return new ReferralPointVote
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Value = value,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    public void Change(int value)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, MinimumValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumValue);

        Value = value;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
