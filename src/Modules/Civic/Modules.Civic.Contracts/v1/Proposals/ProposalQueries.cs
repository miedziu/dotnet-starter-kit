using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Proposals;

/// <summary>
/// Search published civic proposals. Public - reading needs no account;
/// voting needs a Registered user in the proposal's Territory scope.
/// </summary>
/// <param name="Search">Term matched against title and description.</param>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Page size (max 100).</param>
/// <param name="SortBy">One of: created | votes | title.</param>
/// <param name="SortDir">One of: asc | desc.</param>
/// <param name="ScopeLevel">Country | Voivodeship | District | Commune filter, when set.</param>
/// <param name="ScopeId">Territory code filter within <paramref name="ScopeLevel"/>.</param>
/// <param name="ScopeMode">Mine (caller's territory chain) | SameLevel | All, when set.</param>
/// <param name="Tag">Normalized tag filter, when set.</param>
public sealed record SearchProposalsQuery(
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null,
    string? SortDir = null,
    string? ScopeLevel = null,
    int? ScopeId = null,
    string? ScopeMode = null,
    string? Tag = null) : IQuery<PagedResponse<ProposalDto>>;

/// <summary>
/// List Pending proposals visible to the caller for approval: their own, and
/// those in their Territory scope awaiting other users' approvals.
/// </summary>
public sealed record ListPendingProposalsQuery(
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<ProposalDto>>;

/// <summary>Fetch one proposal. Public for Published; Pending only for its creator/eligible approvers.</summary>
/// <param name="ProposalId">Proposal identifier.</param>
public sealed record GetProposalByIdQuery(Guid ProposalId) : IQuery<ProposalDto>;

/// <summary>
/// Create a proposal scoped to a Territory. Any Registered user may create
/// within their own/ancestor scope (subject to the negative-reputation delay;
/// reputation ≥ 20 publishes solo); Admins create without an author, published.
/// </summary>
/// <param name="Title">Short headline.</param>
/// <param name="Description">Full text.</param>
/// <param name="ScopeLevel">Country | Voivodeship | District | Commune.</param>
/// <param name="ScopeId">TERC code (or country id 1) of the scoped territory.</param>
/// <param name="ProposalType">Perpetual | Dated.</param>
/// <param name="EndDateUtc">Required for Dated proposals; ignored for Perpetual.</param>
/// <param name="BodyMarkdown">Optional long-form markdown body.</param>
/// <param name="Tags">Tags to attach (normalized server-side, max 10).</param>
public sealed record CreateProposalCommand(
    string Title,
    string Description,
    string ScopeLevel,
    int ScopeId,
    string ProposalType = "Perpetual",
    DateTime? EndDateUtc = null,
    string? BodyMarkdown = null,
    IReadOnlyList<string>? Tags = null) : ICommand<Guid>;

/// <summary>Edit a proposal's title and description (scope is immutable).</summary>
public sealed record UpdateProposalCommand(
    Guid ProposalId,
    string Title,
    string Description,
    string? BodyMarkdown = null,
    IReadOnlyList<string>? Tags = null) : ICommand<ProposalDto>;

/// <summary>
/// Approve or Disapprove a Pending proposal. Distinct from ProposalVote,
/// which only exists on Published proposals. Requires a Registered user in
/// the proposal's scope other than its creator.
/// </summary>
/// <param name="ProposalId">Proposal identifier.</param>
/// <param name="Approve">True to approve, false to Disapprove.</param>
public sealed record SetProposalApprovalCommand(
    Guid ProposalId,
    bool Approve) : ICommand<ProposalDto>;

/// <summary>Change a Dated proposal's end date. Author or Moderator, in any state.</summary>
public sealed record ChangeProposalEndDateCommand(
    Guid ProposalId,
    DateTime EndDateUtc) : ICommand<ProposalDto>;

/// <summary>Admin override: close voting on any proposal.</summary>
public sealed record CloseProposalCommand(Guid ProposalId) : ICommand<ProposalDto>;

/// <summary>Admin override: reopen voting on a proposal.</summary>
public sealed record ReopenProposalCommand(Guid ProposalId) : ICommand<ProposalDto>;

/// <summary>Moderator-or-Admin soft-delete: hide a proposal, votes retained but uncounted, no penalty.</summary>
public sealed record SoftDeleteProposalCommand(Guid ProposalId) : ICommand<ProposalDto>;

/// <summary>Moderator-or-Admin restore of a soft-deleted proposal.</summary>
public sealed record RestoreProposalCommand(Guid ProposalId) : ICommand<ProposalDto>;

/// <summary>
/// Cast or withdraw the caller's vote. Requires a Registered user in the
/// proposal's Territory scope.
/// </summary>
/// <param name="ProposalId">Proposal identifier.</param>
/// <param name="Voted">True to cast a vote, false to withdraw it.</param>
/// <param name="IsPublic">Public attribution override; null uses the caller's setting.</param>
public sealed record SetProposalVoteCommand(
    Guid ProposalId,
    bool Voted,
    bool? IsPublic = null) : ICommand<ProposalVoteResultDto>;

/// <summary>Publicly attributed voters of a Published proposal (private votes excluded).</summary>
public sealed record GetProposalPublicVotersQuery(Guid ProposalId)
    : IQuery<IReadOnlyList<ProposalPublicVoterDto>>;

/// <summary>
/// Admin hard-delete: permanently purge a proposal and its records, costing
/// a human author -10 reputation. Admin/system proposals have no author.
/// </summary>
public sealed record HardDeleteProposalCommand(Guid ProposalId) : ICommand;
