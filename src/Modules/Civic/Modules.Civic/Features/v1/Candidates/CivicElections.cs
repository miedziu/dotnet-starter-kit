namespace FSH.Modules.Civic.Features.v1.Candidates;

/// <summary>One code-record election. Elections are configuration in code, not a table.</summary>
internal sealed record ElectionDefinition(string Id, string Label, DateTimeOffset EndUtc);

/// <summary>
/// The election registry. Starting a new election (fast 2028 election, 2031,
/// …) is adding a record here and deploying — no table, admin UI or scheduler.
/// The current election is the record with the earliest end still in the future;
/// ended state is derived from the clock on every check, and an ended election
/// is frozen with its votes retained for retrospection.
/// </summary>
internal static class CivicElections
{
    public static readonly ElectionDefinition Parliament2027 = new(
        "2027-parliamentary",
        "Polish parliamentary elections 2027",
        new DateTimeOffset(2027, 10, 17, 23, 59, 59, TimeSpan.Zero));

    public static IReadOnlyList<ElectionDefinition> All { get; } = [Parliament2027];

    public static ElectionDefinition? CurrentAt(DateTimeOffset utcNow) =>
        All.Where(e => e.EndUtc > utcNow).OrderBy(e => e.EndUtc).FirstOrDefault();

    public static ElectionDefinition? GetById(string electionId) =>
        All.FirstOrDefault(e => string.Equals(e.Id, electionId, StringComparison.Ordinal));

    public static bool IsEnded(string electionId, DateTimeOffset utcNow)
    {
        ElectionDefinition? election = GetById(electionId);
        return election is not null && election.EndUtc <= utcNow;
    }
}
