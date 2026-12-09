namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// A registered candidate profile.
/// </summary>
/// <param name="Id">Profile identifier.</param>
/// <param name="FullName">Candidate's full name.</param>
/// <param name="ElectoralDistrictId">Electoral district the candidate is registered in.</param>
/// <param name="ElectoralDistrictNumber">Electoral district number for display.</param>
/// <param name="ElectoralDistrictName">Electoral district name for display.</param>
/// <param name="Party">Party or committee, when declared.</param>
/// <param name="Bio">Short biography.</param>
/// <param name="PhotoUrl">Profile photo URL.</param>
/// <param name="Email">Public contact email.</param>
/// <param name="IsActive">Whether the profile is visible to voters.</param>
/// <param name="CreatedAtUtc">When the profile was registered.</param>
public sealed record RepresentativeDto(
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
    DateTime CreatedAtUtc);
