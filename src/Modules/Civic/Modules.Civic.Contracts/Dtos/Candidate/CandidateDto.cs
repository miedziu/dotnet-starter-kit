namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// A candidate profile for one election, created by its owner.
/// </summary>
/// <param name="Id">Profile identifier.</param>
/// <param name="FullName">Candidate's full name.</param>
/// <param name="ElectoralDistrictId">Electoral district the candidate stands in (derived from their territory).</param>
/// <param name="ElectoralDistrictNumber">Electoral district number for display.</param>
/// <param name="ElectoralDistrictName">Electoral district name for display.</param>
/// <param name="Party">Party or committee, when declared.</param>
/// <param name="Bio">Short biography.</param>
/// <param name="PhotoUrl">Profile photo URL.</param>
/// <param name="Email">Public contact email.</param>
/// <param name="IsActive">Whether the profile is active (not withdrawn) for its election.</param>
/// <param name="ElectionId">Code-record election this candidacy belongs to.</param>
/// <param name="IsMine">Whether the caller owns this candidate profile.</param>
/// <param name="IsElectionEnded">Whether this candidacy's election has ended (frozen for retrospection).</param>
/// <param name="CreatedAtUtc">When the profile was registered.</param>
/// <param name="BodyMarkdown">Optional long-form markdown body, rendered sanitized.</param>
/// <param name="Tags">Normalized tags attached to the candidate.</param>
public sealed record CandidateDto(
    Guid Id,
    string FullName,
    Guid ElectoralDistrictId,
    int ElectoralDistrictNumber,
    string ElectoralDistrictName,
    string? Party,
    string? Bio,
    string? PhotoUrl,
    string? Email,
    bool IsActive,
    string ElectionId,
    bool IsMine,
    bool IsElectionEnded,
    DateTime CreatedAtUtc,
    string? BodyMarkdown = null,
    IReadOnlyList<string>? Tags = null);
