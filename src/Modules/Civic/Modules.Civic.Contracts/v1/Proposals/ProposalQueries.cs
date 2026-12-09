using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Proposals;

/// <summary>
/// Search civic proposals. Public - reading needs no account; voting does.
/// </summary>
/// <param name="Search">Term matched against title and description.</param>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Page size (max 100).</param>
/// <param name="SortBy">One of: created | votes | title.</param>
/// <param name="SortDir">One of: asc | desc.</param>
public sealed record SearchProposalsQuery(
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null,
    string? SortDir = null) : IQuery<PagedResponse<ProposalDto>>;

/// <summary>
/// Fetch one proposal. Public.
/// </summary>
/// <param name="ProposalId">Proposal identifier.</param>
public sealed record GetProposalByIdQuery(Guid ProposalId) : IQuery<ProposalDto>;

/// <summary>
/// Publish a proposal. Requires <c>Permissions.Civic.Proposals.Create</c>.
/// </summary>
/// <param name="Title">Short headline.</param>
/// <param name="Description">Full text.</param>
public sealed record CreateProposalCommand(
    string Title,
    string Description) : ICommand<Guid>;

/// <summary>
/// Cast or withdraw the caller's vote. Requires an authenticated caller holding
/// <c>Permissions.Civic.Proposals.Vote</c>.
/// </summary>
/// <param name="ProposalId">Proposal identifier.</param>
/// <param name="Voted">True to cast a vote, false to withdraw it.</param>
public sealed record SetProposalVoteCommand(
    Guid ProposalId,
    bool Voted) : ICommand<ProposalVoteResultDto>;
