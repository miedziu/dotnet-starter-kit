using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;

namespace FSH.Modules.Civic.Data;

/// <summary>
/// Reference data for the 41 electoral districts. Seeded once; the unique
/// index on <see cref="District.Number"/> makes the per-tenant migration loop
/// idempotent (only the first pass inserts).
/// </summary>
public static class CivicSeedData
{
    /// <summary>The 41 district seat cities, in district order (1-41).</summary>
    private static readonly string[] SeatCities =
    [
        "Warszawa", "Warszawa", "Wrocław", "Bydgoszcz", "Toruń",
        "Lublin", "Chełm", "Zielona Góra", "Łódź", "Piotrków Trybunalski",
        "Sieradz", "Kraków", "Kraków", "Nowy Sącz", "Tarnów",
        "Płock", "Radom", "Siedlce", "Warszawa", "Warszawa",
        "Opole", "Krosno", "Rzeszów", "Białystok", "Gdańsk",
        "Gdynia", "Bielsko-Biała", "Częstochowa", "Gliwice", "Rybnik",
        "Katowice", "Katowice", "Kielce", "Elbląg", "Olsztyn",
        "Kalisz", "Konin", "Piła", "Szczecin", "Koszalin",
        "Szczecin",
    ];

    /// <summary>Builds the 41 districts (idempotent: existing rows are left alone).</summary>
    public static IReadOnlyList<District> BuildDistricts() =>
        [.. Enumerable.Range(1, 41)
            .Select(n => District.Create(n, $"Okręg wyborczy nr {n}", SeatCities[n - 1]))];

    /// <summary>
    /// Three neutral, process-focused starter demands so the vote flow is usable
    /// on a fresh database. Operators can close them and publish their own.
    /// </summary>
    public static IReadOnlyList<Demand> BuildDemands() =>
    [
        Demand.Publish(
            "Publish council voting records",
            "Require every district council to publish searchable, per-vote records within 30 days of each session."),
        Demand.Publish(
            "Open the district budget",
            "Publish district budgets as machine-readable datasets, updated monthly and linked from the district page."),
        Demand.Publish(
            "Monthly citizen Q&A",
            "Hold a public question-and-answer session with the district representative every month, with questions collected online."),
    ];

    /// <summary>Inserts the districts and starter demands when their tables are empty.</summary>
    public static async Task SeedAsync(CivicDbContext dbContext, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        bool anyDistrict = await dbContext.Districts
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!anyDistrict)
        {
            dbContext.Districts.AddRange(BuildDistricts());
        }

        bool anyDemand = await dbContext.Demands
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!anyDemand)
        {
            dbContext.Demands.AddRange(BuildDemands());
        }

        if (!anyDistrict || !anyDemand)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
