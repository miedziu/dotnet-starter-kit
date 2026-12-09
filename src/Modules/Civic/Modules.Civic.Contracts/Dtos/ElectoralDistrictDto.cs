namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>
/// One of the 41 electoral districts (okręgi wyborcze). Not to be confused with
/// a TERC powiat (see <c>CommuneDto</c> / the <c>Districts</c> table).
/// </summary>
/// <param name="Id">Stable identifier.</param>
/// <param name="Number">District number, 1-41.</param>
/// <param name="Code">Display code, e.g. <c>PL-07</c>.</param>
/// <param name="Name">Display name.</param>
/// <param name="SeatCity">City where the district office sits, when known.</param>
/// <param name="RepresentativeCount">How many candidate profiles are registered here.</param>
public sealed record ElectoralDistrictDto(
    Guid Id,
    int Number,
    string Code,
    string Name,
    string? SeatCity,
    int RepresentativeCount);
