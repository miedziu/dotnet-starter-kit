using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.ElectoralDistricts;

/// <summary>
/// List electoral districts. Public.
/// </summary>
/// <param name="Search">Optional term matched against name and code.</param>
public sealed record GetElectoralDistrictsQuery(string? Search = null)
    : IQuery<IReadOnlyList<ElectoralDistrictDto>>;

/// <summary>
/// Fetch one electoral district. Public.
/// </summary>
/// <param name="ElectoralDistrictId">Electoral district identifier.</param>
public sealed record GetElectoralDistrictByIdQuery(Guid ElectoralDistrictId)
    : IQuery<ElectoralDistrictDto>;
