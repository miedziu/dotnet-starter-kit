namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// A TERC commune (gmina) that contains at least one city-level locality. The
/// frontend hardcodes the voivodeship and powiat lists, so communes are the
/// only territory level fetched from the API.
/// </summary>
/// <param name="Code">7-digit TERC code.</param>
/// <param name="DistrictCode">4-digit TERC powiat code.</param>
/// <param name="Name">Display name.</param>
/// <param name="Type">TERC type: 1 urban, 2 rural, 4 city in urban-rural, 5 rural area in urban-rural, 8 Warsaw district, 9 delegatura.</param>
/// <param name="CityCount">Number of city-level localities under this commune.</param>
public sealed record CommuneDto(
    int Code,
    int DistrictCode,
    string Name,
    int Type,
    int CityCount = 0);
