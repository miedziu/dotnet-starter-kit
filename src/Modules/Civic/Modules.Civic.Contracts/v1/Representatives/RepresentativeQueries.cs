using FSH.Framework.Shared.Persistence;
using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Representatives;

/// <summary>
/// Search registered candidate profiles. Public - voting needs a sign-in,
/// browsing does not.
/// </summary>
/// <param name="Search">Term matched against name, party and district name.</param>
/// <param name="ElectoralDistrictId">Restrict results to one electoral district.</param>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Page size (max 100).</param>
/// <param name="SortBy">One of: name | district | created.</param>
/// <param name="SortDir">One of: asc | desc.</param>
public sealed record SearchRepresentativesQuery(
    string? Search = null,
    Guid? ElectoralDistrictId = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null,
    string? SortDir = null) : IQuery<PagedResponse<RepresentativeDto>>;

/// <summary>
/// Fetch one candidate profile. Public.
/// </summary>
/// <param name="RepresentativeId">Profile identifier.</param>
public sealed record GetRepresentativeByIdQuery(Guid RepresentativeId) : IQuery<RepresentativeDto>;

/// <summary>
/// Register a candidate profile. Requires an authenticated caller holding
/// <c>Permissions.Civic.Representatives.Create</c>.
/// </summary>
/// <param name="FullName">Candidate's full name.</param>
/// <param name="ElectoralDistrictId">Electoral district the candidate runs in.</param>
/// <param name="Party">Party or committee.</param>
/// <param name="Bio">Short biography.</param>
/// <param name="PhotoUrl">Profile photo URL.</param>
/// <param name="Email">Public contact email.</param>
public sealed record CreateRepresentativeCommand(
    string FullName,
    Guid ElectoralDistrictId,
    string? Party = null,
    string? Bio = null,
    string? PhotoUrl = null,
    string? Email = null) : ICommand<Guid>;
