using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One user's vote on one proposal. The composite key (ProposalId, UserIntId) is
/// the source of truth for "one person, one vote" - the handler checks first
/// for a friendly response, the key wins any race. The voter is referenced by
/// internal <c>CivicUserProfile.Id</c>; the proposal keeps its public
/// Guid id. <see cref="IsPublic"/> is the voter's per-vote visibility choice
/// (default private); <see cref="UpdatedAtUtc"/> anchors the 30s change cooldown.
/// </summary>
public sealed class ProposalVote : IGlobalEntity
{
    public Guid ProposalId { get; private set; }

    public int UserIntId { get; private set; }

    public bool IsPublic { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    private ProposalVote() { }

    internal static ProposalVote Cast(Guid proposalId, int userIntId, bool isPublic = false)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(proposalId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);

        return new ProposalVote
        {
            ProposalId = proposalId,
            UserIntId = userIntId,
            IsPublic = isPublic,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Changes the voter's visibility choice. Returns false when unchanged.</summary>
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
