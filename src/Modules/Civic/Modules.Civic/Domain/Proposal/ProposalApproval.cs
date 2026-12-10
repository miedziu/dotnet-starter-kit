using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One eligible user's approval or Disapprove on a Pending proposal — distinct
/// from a ProposalVote, which only exists on Published proposals. The weight
/// is the voter's reputation (floored at 0) snapshotted at their latest act;
/// a non-positive reputation records a ghost vote that exists but counts 0.
/// </summary>
public sealed class ProposalApproval : IGlobalEntity
{
    public Guid ProposalId { get; private set; }

    public int UserIntId { get; private set; }

    public bool IsApprove { get; private set; }

    /// <summary>Reputation weight snapshot (0 for ghost votes).</summary>
    public int Weight { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private ProposalApproval() { }

    public static ProposalApproval Cast(Guid proposalId, int userIntId, bool isApprove, int weight)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(proposalId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);

        return new ProposalApproval
        {
            ProposalId = proposalId,
            UserIntId = userIntId,
            IsApprove = isApprove,
            Weight = Math.Max(0, weight),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Switches direction and re-snapshots the weight at the new act.</summary>
    public void Change(bool isApprove, int weight)
    {
        IsApprove = isApprove;
        Weight = Math.Max(0, weight);
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
