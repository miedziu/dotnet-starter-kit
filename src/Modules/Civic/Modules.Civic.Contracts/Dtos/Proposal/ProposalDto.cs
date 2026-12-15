namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// A civic proposal scoped to a Territory, with its publication state and the
/// caller's rights over it resolved server-side for display.
/// </summary>
/// <param name="Id">Proposal identifier.</param>
/// <param name="Title">Short headline.</param>
/// <param name="Description">Full text of the proposal.</param>
/// <param name="ScopeLevel">Country | Voivodeship | District | Commune.</param>
/// <param name="ScopeId">TERC code (or country id) of the scoped territory.</param>
/// <param name="ScopeName">Display name of the scoped territory.</param>
/// <param name="ProposalType">Perpetual | Dated.</param>
/// <param name="EndDateUtc">End date for Dated proposals; null for Perpetual.</param>
/// <param name="IsPublished">Whether the proposal has passed approval (false while Pending).</param>
/// <param name="IsOpen">Whether voting is currently open.</param>
/// <param name="VoteCount">Number of distinct voters on the published proposal.</param>
/// <param name="HasVoted">Whether the calling user has voted (always false for anonymous callers).</param>
/// <param name="IsAuthor">Whether the caller created this proposal (Admin/system proposals have no author).</param>
/// <param name="CanEdit">Whether the caller may edit title/description right now.</param>
/// <param name="CanChangeEndDate">Whether the caller may change the end date (author or moderator).</param>
/// <param name="CanSoftDelete">Whether the caller may soft-delete (moderator or Admin).</param>
/// <param name="CanHardDelete">Whether the caller may hard-delete (Admin).</param>
/// <param name="CanCloseReopen">Whether the caller may close/reopen (Admin).</param>
/// <param name="ApprovalWeight">Creator-plus-approver reputation weight while Pending.</param>
/// <param name="ApprovalThreshold">Reputation weight needed to publish (currently 2).</param>
/// <param name="ApproveCount">Counted (positive-weight) approvals while Pending.</param>
/// <param name="DisapproveCount">Counted (positive-weight) Disapproves while Pending.</param>
/// <param name="CreatedAtUtc">When the proposal was created.</param>
/// <param name="BodyMarkdown">Optional long-form markdown body, rendered sanitized.</param>
/// <param name="Tags">Normalized tags attached to the proposal.</param>
/// <param name="MyVoteIsPublic">Whether the caller's vote is publicly attributed.</param>
public sealed record ProposalDto(
    Guid Id,
    string Title,
    string Description,
    string ScopeLevel,
    int ScopeId,
    string ScopeName,
    string ProposalType,
    DateTime? EndDateUtc,
    bool IsPublished,
    bool IsOpen,
    int VoteCount,
    bool HasVoted,
    bool IsAuthor,
    bool CanEdit,
    bool CanChangeEndDate,
    bool CanSoftDelete,
    bool CanHardDelete,
    bool CanCloseReopen,
    int ApprovalWeight,
    int ApprovalThreshold,
    int ApproveCount,
    int DisapproveCount,
    DateTime CreatedAtUtc,
    string? BodyMarkdown = null,
    IReadOnlyList<string>? Tags = null,
    bool MyVoteIsPublic = false);

/// <summary>
/// Result of casting or withdrawing a vote.
/// </summary>
/// <param name="VoteCount">Vote total after the change.</param>
/// <param name="HasVoted">Whether the caller currently has a vote on the proposal.</param>
/// <param name="IsPublic">Whether the caller's vote is publicly attributed.</param>
public sealed record ProposalVoteResultDto(int VoteCount, bool HasVoted, bool IsPublic = false);

/// <summary>One publicly attributed ProposalVote (private votes never appear here).</summary>
/// <param name="UserName">Voter public handle; null when the profile no longer exists.</param>
public sealed record ProposalPublicVoterDto(string? UserName = null);
