using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A user's CandidateVote in one Election. The composite key
/// (ElectionId, UserIntId) is one vote per user per election — casting again
/// moves the vote (and with it the whole current balance); withdrawing
/// deletes it. The weight is never stored: it is 5 Base points plus the
/// voter's referral count multiplied by the current referral point value,
/// so changing that value rescales every vote consistently. Rows are
/// retained after an election ends, for retrospection. <see cref="IsPublic"/>
/// is the voter's per-vote visibility choice (default private);
/// <see cref="UpdatedAtUtc"/> anchors the 30s change cooldown.
/// </summary>
public sealed class CandidateVote : IGlobalEntity
{
    public string ElectionId { get; private set; } = default!;

    public int UserIntId { get; private set; }

    public Guid CandidateId { get; private set; }

    public bool IsPublic { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private CandidateVote() { }

    public static CandidateVote Cast(string electionId, int userIntId, Guid candidateId, bool isPublic = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(electionId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);
        ArgumentOutOfRangeException.ThrowIfEqual(candidateId, Guid.Empty);

        return new CandidateVote
        {
            ElectionId = electionId,
            UserIntId = userIntId,
            CandidateId = candidateId,
            IsPublic = isPublic,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    public void MoveTo(Guid candidateId, bool? isPublic = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(candidateId, Guid.Empty);
        CandidateId = candidateId;
        if (isPublic is { } publicValue)
        {
            IsPublic = publicValue;
        }

        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Changes only the visibility choice. Returns false when unchanged.</summary>
    public bool SetPublic(bool isPublic)
    {
        if (IsPublic == isPublic)
        {
            return false;
        }

        IsPublic = isPublic;
        UpdatedAtUtc = DateTime.UtcNow;
        return true;
    }
}
