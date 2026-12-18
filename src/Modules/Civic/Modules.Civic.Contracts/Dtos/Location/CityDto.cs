namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// A city-level territory below a TERC commune: an independent SIMC locality
/// (village, town, Warsaw district or delegatura).
/// </summary>
/// <param name="Code">7-digit SIMC code (<c>SYM</c>).</param>
/// <param name="CommuneCode">7-digit TERC commune code.</param>
/// <param name="Name">Display name.</param>
/// <param name="Kind">SIMC locality kind (RM): 1 village, 95 Warsaw district, 96 town, 98 delegatura.</param>
public sealed record CityDto(
    int Code,
    int CommuneCode,
    string Name,
    int Kind);
