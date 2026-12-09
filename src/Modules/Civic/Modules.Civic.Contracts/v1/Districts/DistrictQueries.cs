using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Districts;

/// <summary>
/// List electoral districts. Public.
/// </summary>
/// <param name="Search">Optional term matched against name and code.</param>
public sealed record GetDistrictsQuery(string? Search = null) : IQuery<IReadOnlyList<DistrictDto>>;

/// <summary>
/// Fetch one district. Public.
/// </summary>
/// <param name="DistrictId">District identifier.</param>
public sealed record GetDistrictByIdQuery(Guid DistrictId) : IQuery<DistrictDto>;
