using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A user's CandidateVote in one Election. The composite key
/// (ElectionId, UserIntId) is one vote per user per election — casting again
/// moves the vote (and with it the whole current balance); withdrawing
/// deletes it. The weight is never stored: it is 5 Base points plus the
/// voter's referral count multiplied by the current referral point value,
/// so changing that value rescales every vote consistently. Rows are
/// retained after an election ends, for retrospection.
/// </summary>
public sealed class CandidateVote : IGlobalEntity
{
    public string ElectionId { get; private set; } = default!;

    public int UserIntId { get; private set; }

    public Guid CandidateId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private CandidateVote() { }

    public static CandidateVote Cast(string electionId, int userIntId, Guid candidateId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(electionId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);
        ArgumentOutOfRangeException.ThrowIfEqual(candidateId, Guid.Empty);

        return new CandidateVote
        {
            ElectionId = electionId,
            UserIntId = userIntId,
            CandidateId = candidateId,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    public void MoveTo(Guid candidateId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(candidateId, Guid.Empty);
        CandidateId = candidateId;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
