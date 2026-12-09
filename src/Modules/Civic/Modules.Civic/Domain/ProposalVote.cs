using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One user's vote on one proposal. The composite key (ProposalId, UserIntId) is
/// the source of truth for "one person, one vote" - the handler checks first
/// for a friendly response, the key wins any race. The voter is referenced by
/// internal <see cref="CivicUserProfile.IntId"/>; the proposal keeps its public
/// Guid id.
/// </summary>
public sealed class ProposalVote : IGlobalEntity
{
    public Guid ProposalId { get; private set; }

    public int UserIntId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    private ProposalVote() { }

    internal static ProposalVote Cast(Guid proposalId, int userIntId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(proposalId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userIntId);

        return new ProposalVote
        {
            ProposalId = proposalId,
            UserIntId = userIntId,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }
}
