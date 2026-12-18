using System.Globalization;
using System.Text;
using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace FSH.Modules.Civic.Data;

/// <summary>
/// Imports the TERC reference data. The canonical source is the committed
/// <c>Data/Seed/teryt_terc.csv</c> (UTF-8, semicolon separated, columns
/// <c>woj;pow;gmi;rodz;nazwa</c>). Those rows are copied verbatim into the raw
/// <c>public.teryt_terc</c> table and then normalised into
/// <see cref="Voivodeship"/>, <see cref="District"/> and <see cref="Commune"/>.
///
/// A separate <c>Data/Seed/powiaty_okregi.csv</c> (<c>powiatCode;okregNumber</c>)
/// supplies the powiat-to-electoral-district mapping used to resolve a user's
/// own electoral district at registration.
///
/// Both files are optional: when a file is absent the importer logs a warning
/// and leaves the corresponding tables untouched instead of failing startup.
/// </summary>
public static class TercSeed
{
    public const string TercFileName = "teryt_terc.csv";
    public const string MappingFileName = "powiaty_okregi.csv";

    public static string SeedDirectory => Path.Combine(AppContext.BaseDirectory, "Data", "Seed");

    public sealed record RawRow(short Woj, short? Pow, short? Gmi, short? Rodz, string Nazwa);

    public sealed record Snapshot(
        IReadOnlyList<(int Code, string Name)> Voivodeships,
        IReadOnlyList<(int Code, int VoivodeshipCode, string Name)> Districts,
        IReadOnlyList<(int Code, int DistrictCode, string Name, int Type)> Communes,
        IReadOnlyList<RawRow> Raw);

    public static Snapshot ParseTerc(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var voivodeships = new Dictionary<int, string>();
        var districts = new Dictionary<int, (int VoivodeshipCode, string Name)>();
        var communes = new Dictionary<int, (int DistrictCode, string Name, int Type)>();
        var raw = new List<RawRow>();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split(';');
            if (parts.Length < 5) continue;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int woj))
            {
                // Header row.
                continue;
            }

            int? pow = ParseNullable(parts[1]);
            int? gmi = ParseNullable(parts[2]);
            int? rodz = ParseNullable(parts[3]);
            // The canonical export has seven columns
            // (WOJ;POW;GMI;RODZ;NAZWA;NAZWA_DOD;STAN_NA). The display name is
            // always column five; the trailing columns are hints, not part of it.
            string name = parts[4].Trim();
            if (name.Length == 0) continue;

            raw.Add(new RawRow(
                (short)woj,
                pow is null ? null : (short)pow.Value,
                gmi is null ? null : (short)gmi.Value,
                rodz is null ? null : (short)rodz.Value,
                name));

            if (pow is null)
            {
                voivodeships[woj] = name;
                continue;
            }

            int districtCode = (woj * 100) + pow.Value;
            if (gmi is null)
            {
                districts[districtCode] = (woj, name);
                continue;
            }

            int type = rodz ?? 0;
            int communeCode = (woj * 100_000) + (pow.Value * 1_000) + (gmi.Value * 10) + type;
            communes[communeCode] = (districtCode, name, type);
        }

        return new Snapshot(
            [.. voivodeships.Select(kv => (kv.Key, kv.Value))],
            [.. districts.Select(kv => (kv.Key, kv.Value.VoivodeshipCode, kv.Value.Name))],
            [.. communes.Select(kv => (kv.Key, kv.Value.DistrictCode, kv.Value.Name, kv.Value.Type))],
            raw);
    }

    /// <summary>Parses <c>powiatCode;okregNumber</c> rows into a code map.</summary>
    public static IReadOnlyDictionary<int, int> ParseMapping(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var map = new Dictionary<int, int>();
        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split(';');
            if (parts.Length < 2) continue;
            if (!int.TryParse(parts[0].Trim(), out int powiat)) continue;
            if (!int.TryParse(parts[1].Trim(), out int okreg)) continue;
            map[powiat] = okreg;
        }

        return map;
    }

    public static async Task SeedAsync(
        CivicDbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);

        bool hasTerritories = await dbContext.Voivodeships
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);
        bool hasCities = await dbContext.Cities
            .AnyAsync(cancellationToken)
            .ConfigureAwait(false);

        // Loading/parsing the SIMC snapshot is only needed while one of the two
        // datasets is still empty; per-tenant seeding passes run after the first
        // pass has populated both and can skip the file read entirely.
        IReadOnlyList<CitySeed.Row> cityRows = [];
        if (!hasTerritories || !hasCities)
        {
            cityRows = await CitySeed
                .LoadAsync(logger, cancellationToken)
                .ConfigureAwait(false);
        }

        if (!hasTerritories)
        {
            HashSet<int> communeCodesWithCities = [.. cityRows.Select(r => r.CommuneCode)];
            string path = Path.Combine(SeedDirectory, TercFileName);
            if (!File.Exists(path))
            {
                logger.LogWarning(
                    "[Civic] TERC seed file not found at {Path}; territory tables left empty.",
                    path);
            }
            else
            {
                string[] tercLines = await File
                    .ReadAllLinesAsync(path, Encoding.UTF8, cancellationToken)
                    .ConfigureAwait(false);
                Snapshot snapshot = ParseTerc(tercLines);
                // A commune is a Territory only when it contains at least one
                // city-level locality (SIMC row). TERC's aggregate urban-rural
                // row (RODZ=3) has no localities of its own, and any gmina
                // without a matching SIMC row is skipped so empty gminas never
                // reach the normalised Communes table. When no commune matches
                // (SIMC data missing or the snapshots do not overlap), the
                // whole territory import is skipped and the tables stay empty,
                // so a later run with complete reference data can retry instead
                // of being blocked by partially seeded voivodeships/districts.
                IReadOnlyList<(int Code, int DistrictCode, string Name, int Type)> communes =
                    [.. snapshot.Communes.Where(c => communeCodesWithCities.Contains(c.Code))];

                if (communes.Count == 0)
                {
                    logger.LogWarning(
                        "[Civic] no TERC communes contain a SIMC locality ({Communes} TERC communes, {CityRows} SIMC rows); territory tables left empty.",
                        snapshot.Communes.Count,
                        cityRows.Count);
                }
                else
                {
                    dbContext.Voivodeships.AddRange(
                        snapshot.Voivodeships.Select(v => Voivodeship.Create(v.Code, v.Name)));
                    dbContext.Districts.AddRange(
                        snapshot.Districts.Select(d => District.Create(d.Code, d.VoivodeshipCode, d.Name)));
                    dbContext.Communes.AddRange(
                        communes.Select(c => Commune.Create(c.Code, c.DistrictCode, c.Name, c.Type)));

                    await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                    await InsertRawRowsAsync(dbContext, snapshot.Raw, logger, cancellationToken)
                        .ConfigureAwait(false);

                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation(
                            "[Civic] imported {Voivodeships} voivodeships, {Districts} districts, {Communes} communes",
                            snapshot.Voivodeships.Count,
                            snapshot.Districts.Count,
                            communes.Count);
                    }
                }
            }
        }

        if (!hasCities)
        {
            await CitySeed.SeedAsync(dbContext, cityRows, logger, cancellationToken).ConfigureAwait(false);
        }

        await ApplyElectoralMappingAsync(dbContext, logger, cancellationToken).ConfigureAwait(false);
    }

    private static async Task ApplyElectoralMappingAsync(
        CivicDbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        bool districtsMapped = await dbContext.Districts
            .AnyAsync(d => d.ElectoralDistrictId != null, cancellationToken)
            .ConfigureAwait(false);
        if (districtsMapped) return;

        string path = Path.Combine(SeedDirectory, MappingFileName);
        if (!File.Exists(path))
        {
            logger.LogWarning(
                "[Civic] powiat-to-electoral-district mapping not found at {Path}; electoral chat posting stays disabled until it exists.",
                path);
            return;
        }

        string[] mappingLines = await File
            .ReadAllLinesAsync(path, Encoding.UTF8, cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyDictionary<int, int> mapping = ParseMapping(mappingLines);
        if (mapping.Count == 0) return;

        var districts = await dbContext.Districts
            .Where(d => mapping.Keys.Contains(d.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var electoralByNumber = await dbContext.ElectoralDistricts
            .ToDictionaryAsync(d => d.Number, d => d.Id, cancellationToken)
            .ConfigureAwait(false);

        foreach (var district in districts)
        {
            if (electoralByNumber.TryGetValue(mapping[district.Id], out Guid electoralId))
            {
                district.MapElectoralDistrict(electoralId);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("[Civic] mapped {Count} districts to electoral districts", districts.Count);
        }
    }

    private static async Task InsertRawRowsAsync(
        CivicDbContext dbContext,
        IReadOnlyList<RawRow> rows,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return;

        try
        {
            int[] woj = [.. rows.Select(r => (int)r.Woj)];
            int?[] pow = [.. rows.Select(r => (int?)r.Pow)];
            int?[] gmi = [.. rows.Select(r => (int?)r.Gmi)];
            int?[] rodz = [.. rows.Select(r => (int?)r.Rodz)];
            string[] nazwa = [.. rows.Select(r => r.Nazwa)];

            await dbContext.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO public.teryt_terc (woj, pow, gmi, rodz, nazwa)
                SELECT w::smallint, p::smallint, g::smallint, r::smallint, n
                FROM unnest(@woj::int[], @pow::int[], @gmi::int[], @rodz::int[], @nazwa::text[])
                    AS t(w, p, g, r, n)
                """,
                [
                    new NpgsqlParameter("woj", woj),
                    new NpgsqlParameter("pow", pow),
                    new NpgsqlParameter("gmi", gmi),
                    new NpgsqlParameter("rodz", rodz),
                    new NpgsqlParameter("nazwa", nazwa),
                ],
                cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "[Civic] could not populate public.teryt_terc; normalised tables were still written.");
        }
    }

    private static int? ParseNullable(string value) =>
        int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : null;
}
