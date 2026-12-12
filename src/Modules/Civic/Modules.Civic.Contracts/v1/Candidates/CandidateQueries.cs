using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Candidates;

/// <summary>
/// Search candidate profiles for the current election. Public - voting needs
/// a sign-in, browsing does not.
/// </summary>
/// <param name="Search">Term matched against name and party.</param>
/// <param name="ElectoralDistrictId">Restrict results to one electoral district.</param>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Page size (max 100).</param>
/// <param name="SortBy">One of: name | district | created.</param>
/// <param name="SortDir">One of: asc | desc.</param>
/// <param name="Tag">Normalized tag filter, when set.</param>
public sealed record SearchCandidatesQuery(
    string? Search = null,
    Guid? ElectoralDistrictId = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null,
    string? SortDir = null,
    string? Tag = null) : IQuery<PagedResponse<CandidateDto>>;

/// <summary>Fetch one candidate profile. Public.</summary>
/// <param name="CandidateId">Profile identifier.</param>
public sealed record GetCandidateByIdQuery(Guid CandidateId) : IQuery<CandidateDto>;

/// <summary>Fetch the caller's own candidate profile for the current election, when one exists.</summary>
public sealed record GetMyCandidateQuery : IQuery<CandidateDto?>;

/// <summary>
/// Create the caller's own candidate profile for the current election.
/// Requires a completed registration; the electoral district is derived from
/// the caller's territory. At most one profile per user per election.
/// </summary>
/// <param name="FullName">Candidate's full name.</param>
/// <param name="Party">Party or committee.</param>
/// <param name="Bio">Short biography.</param>
/// <param name="PhotoUrl">Profile photo URL.</param>
/// <param name="Email">Public contact email.</param>
/// <param name="CastVoteOnMe">When true (default), the caller's CandidateVote moves to this new profile.</param>
/// <param name="BodyMarkdown">Optional long-form markdown body.</param>
/// <param name="Tags">Tags to attach (normalized server-side, max 10).</param>
public sealed record CreateCandidateCommand(
    string FullName,
    string? Party = null,
    string? Bio = null,
    string? PhotoUrl = null,
    string? Email = null,
    bool CastVoteOnMe = true,
    string? BodyMarkdown = null,
    IReadOnlyList<string>? Tags = null) : ICommand<Guid>;

/// <summary>Update the caller's own candidate profile fields.</summary>
public sealed record UpdateMyCandidateCommand(
    string FullName,
    string? Party = null,
    string? Bio = null,
    string? PhotoUrl = null,
    string? Email = null,
    string? BodyMarkdown = null,
    IReadOnlyList<string>? Tags = null) : ICommand<CandidateDto>;

/// <summary>Withdraw the caller's candidate profile (inactive; votes retained but uncounted).</summary>
public sealed record WithdrawMyCandidateCommand : ICommand<CandidateDto>;

/// <summary>Reactivate the caller's candidate profile while its election is still running.</summary>
public sealed record ReactivateMyCandidateCommand : ICommand<CandidateDto>;

/// <summary>Delete the caller's candidate profile (hidden; votes retained but uncounted).</summary>
public sealed record DeleteMyCandidateCommand : ICommand<CandidateDto>;

/// <summary>Commit the caller's whole points balance to one candidate in the current election.</summary>
/// <param name="CandidateId">Chosen candidate.</param>
/// <param name="IsPublic">Public attribution override; null uses the caller's setting.</param>
public sealed record CastCandidateVoteCommand(
    Guid CandidateId,
    bool? IsPublic = null) : ICommand<MyPointsDto>;

/// <summary>Withdraw the caller's CandidateVote in the current election and free the balance.</summary>
public sealed record WithdrawCandidateVoteCommand : ICommand<MyPointsDto>;

/// <summary>Public support totals for one candidate.</summary>
/// <param name="CandidateId">Candidate to inspect.</param>
public sealed record GetCandidateSupportQuery(Guid CandidateId)
    : IQuery<CandidateSupportDto>;
