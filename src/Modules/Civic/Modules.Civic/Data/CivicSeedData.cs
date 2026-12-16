using System.Globalization;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Data;

/// <summary>
/// Reference data for the 41 electoral districts plus the TERC territory
/// import. Seeded once; every step checks for existing rows so the per-tenant
/// migration loop stays idempotent (only the first pass inserts).
/// </summary>
public static class CivicSeedData
{
    /// <summary>The 41 electoral-district seat cities, in district order (1-41).</summary>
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

    /// <summary>Builds the 41 electoral districts (idempotent: existing rows are left alone).</summary>
    public static IReadOnlyList<ElectoralDistrict> BuildElectoralDistricts() =>
        [.. Enumerable.Range(1, 41)
            .Select(n => ElectoralDistrict.Create(n, $"Okręg wyborczy nr {n}", SeatCities[n - 1]))];

    /// <summary>
    /// Three neutral, process-focused starter proposals so the vote flow is usable
    /// on a fresh database. Operators can close them and publish their own.
    /// </summary>
    public static IReadOnlyList<Proposal> BuildProposals() =>
    [
        Proposal.Publish(
            "Publikowanie protokołów głosowań rad",
            "Wymagać, aby każda rada powiatu publikowała przeszukiwalne protokoły głosowań imiennych w ciągu 30 dni od każdej sesji."),
        Proposal.Publish(
            "Otwarty budżet powiatu",
            "Publikować budżety powiatów jako zbiory danych w formacie maszynowym, aktualizowane co miesiąc i powiązane ze stroną powiatu."),
        Proposal.Publish(
            "Miesięczne pytania i odpowiedzi obywatelskie",
            "Organizować co miesiąc publiczne spotkanie pytań i odpowiedzi z kandydatem powiatu, z pytaniami zbieranymi online."),
    ];

    /// <summary>Inserts reference data and runs the TERC import when the tables are empty.</summary>
    public static async Task SeedAsync(
        CivicDbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);

        bool anyDistrict = await dbContext.ElectoralDistricts
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!anyDistrict)
        {
            dbContext.ElectoralDistricts.AddRange(BuildElectoralDistricts());
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        bool anyCountry = await dbContext.Countries
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!anyCountry)
        {
            dbContext.Countries.Add(Country.Create(Country.PolandId, "Polska"));
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        bool anyProposal = await dbContext.Proposals
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!anyProposal)
        {
            dbContext.Proposals.AddRange(BuildProposals());
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        // Initial stored referral average; the daily job overwrites it.
        bool hasReferralAverage = await dbContext.CivicSettings
            .AnyAsync(s => s.Key == CivicSetting.ReferralAverageValueKey, cancellationToken)
            .ConfigureAwait(false);
        if (!hasReferralAverage)
        {
            dbContext.CivicSettings.Add(CivicSetting.Create(
                CivicSetting.ReferralAverageValueKey,
                ReferralPointVote.MinimumValue.ToString(CultureInfo.InvariantCulture)));
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        await TercSeed.SeedAsync(dbContext, logger, cancellationToken).ConfigureAwait(false);
    }
}
