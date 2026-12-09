namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// A civic demand that signed-in users can vote on.
/// </summary>
/// <param name="Id">Demand identifier.</param>
/// <param name="Title">Short headline.</param>
/// <param name="Description">Full text of the demand.</param>
/// <param name="IsOpen">Whether voting is still open.</param>
/// <param name="VoteCount">Number of distinct signed-in voters.</param>
/// <param name="HasVoted">Whether the calling user has voted (always false for anonymous callers).</param>
/// <param name="CreatedAtUtc">When the demand was published.</param>
public sealed record DemandDto(
    Guid Id,
    string Title,
    string Description,
    bool IsOpen,
    int VoteCount,
    bool HasVoted,
    DateTime CreatedAtUtc);

/// <summary>
/// Result of casting or withdrawing a vote.
/// </summary>
/// <param name="VoteCount">Vote total after the change.</param>
/// <param name="HasVoted">Whether the caller currently has a vote on the demand.</param>
public sealed record DemandVoteResultDto(int VoteCount, bool HasVoted);
