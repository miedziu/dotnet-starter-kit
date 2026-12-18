using System.Globalization;
using System.Text;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Data;

/// <summary>
/// Imports the committed SIMC snapshot used for the city level. The file is a
/// filtered extract of the official GUS SIMC register (independent localities of
/// kind village/town plus Warsaw districts and delegatury), with
/// <c>STAN_NA</c> recording the snapshot date. Rows are matched to TERC communes
/// by <c>woj/pow/gmi/rodz_gmi</c>; a commune with no city row is not offered.
/// </summary>
public static class CitySeed
{
    public const string FileName = "simc_cities_filtered.csv";

    public sealed record Row(int Code, int CommuneCode, string Name, int Kind);

    /// <summary>Loads and parses the committed SIMC snapshot; a missing file is a warning, not a failure.</summary>
    public static async Task<IReadOnlyList<Row>> LoadAsync(
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(logger);

        string path = Path.Combine(TercSeed.SeedDirectory, FileName);
        if (!File.Exists(path))
        {
            logger.LogWarning(
                "[Civic] SIMC seed file not found at {Path}; city-level territories left empty.",
                path);
            return [];
        }

        string[] lines = await File
            .ReadAllLinesAsync(path, Encoding.UTF8, cancellationToken)
            .ConfigureAwait(false);
        return Parse(lines);
    }

    /// <summary>Parses the filtered SIMC CSV (semicolon separated, header row present).</summary>
    public static IReadOnlyList<Row> Parse(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        // Two villages can share a name and kind within one commune. Keep one
        // deterministic row (the lowest SIMC code) so pickers stay unambiguous.
        var byName = new Dictionary<(int CommuneCode, string Name, int Kind), Row>();
        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split(';');
            if (parts.Length < 9) continue;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int woj)
                || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int pow)
                || !int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int gmi)
                || !int.TryParse(parts[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int rodz)
                || !int.TryParse(parts[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int kind)
                || !int.TryParse(parts[7].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int code)
                || !int.TryParse(parts[8].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parentCode))
            {
                // Header row or malformed line.
                continue;
            }

            if (code != parentCode || !IsSupportedKind(woj, pow, kind)) continue;

            string name = parts[6].Trim();
            if (name.Length == 0) continue;

            int communeCode = (woj * 100_000) + (pow * 1_000) + (gmi * 10) + rodz;
            var key = (communeCode, name, kind);
            var row = new Row(code, communeCode, name, kind);
            if (!byName.TryGetValue(key, out Row? existing) || code < existing.Code)
            {
                byName[key] = row;
            }
        }

        return [.. byName.Values.OrderBy(r => r.CommuneCode).ThenBy(r => r.Code)];
    }

    /// <summary>Inserts city rows once, after their communes exist.</summary>
    public static async Task SeedAsync(
        CivicDbContext dbContext,
        IReadOnlyList<Row> rows,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(logger);

        if (rows.Count == 0) return;

        bool hasCities = await dbContext.Cities
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        if (hasCities) return;

        HashSet<int> communeCodes = [.. await dbContext.Communes
            .Select(c => c.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false)];

        var cities = rows
            .Where(r => communeCodes.Contains(r.CommuneCode))
            .Select(r => City.Create(r.Code, r.CommuneCode, r.Name, r.Kind))
            .ToList();
        if (cities.Count == 0) return;

        dbContext.Cities.AddRange(cities);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("[Civic] imported {Count} city-level localities", cities.Count);
        }
    }

    private static bool IsSupportedKind(int woj, int pow, int kind) =>
        kind is 1 or 96
        || (kind == 95 && woj == 14 && pow == 65)
        || (kind == 98 && (woj, pow) is (2, 64) or (10, 61) or (12, 61) or (30, 64));
}
