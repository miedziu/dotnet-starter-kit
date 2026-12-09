using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One user's vote on one demand. The unique (DemandId, UserId) index is the
/// source of truth for "one person, one vote" - the handler checks first for a
/// friendly response, the index wins any race.
/// </summary>
public sealed class DemandVote : BaseEntity<Guid>, IGlobalEntity
{
    public Guid DemandId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    private DemandVote() { }

    internal static DemandVote Cast(Guid demandId, Guid userId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(demandId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        return new DemandVote
        {
            Id = Guid.CreateVersion7(),
            DemandId = demandId,
            UserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
        };
    }
}
