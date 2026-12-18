using FSH.Modules.Civic.Contracts.Dtos;
using Mediator;

namespace FSH.Modules.Civic.Contracts.v1.Territories;

/// <summary>List the communes of one TERC powiat. Public.</summary>
/// <param name="DistrictCode">4-digit TERC powiat code.</param>
public sealed record GetCommunesByDistrictQuery(int DistrictCode) : IQuery<IReadOnlyList<CommuneDto>>;

/// <summary>Fetch one TERC commune. Public.</summary>
/// <param name="Code">7-digit TERC commune code.</param>
public sealed record GetCommuneByCodeQuery(int Code) : IQuery<CommuneDto>;

/// <summary>Lists the city-level localities of one commune.</summary>
public sealed record GetCitiesByCommuneQuery(int CommuneCode) : IQuery<IReadOnlyList<CityDto>>;

/// <summary>Fetches one city-level locality by its SIMC code.</summary>
public sealed record GetCityByCodeQuery(int Code) : IQuery<CityDto>;

/// <summary>List countries (the root territory level). Public.</summary>
public sealed record GetCountriesQuery : IQuery<IReadOnlyList<CountryDto>>;
