namespace FSH.Modules.Civic.Contracts.Dtos;

/// <summary>The root territory level (whole country), scope of country-wide proposals.</summary>
/// <param name="Id">Country identifier (1 = Polska).</param>
/// <param name="Name">Display name.</param>
public sealed record CountryDto(int Id, string Name);
