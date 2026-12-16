namespace FSH.Modules.Civic.Features.v1;

/// <summary>
/// Builds a database-side "contains" pattern from raw user input. The LIKE
/// wildcards (<c>%</c>, <c>_</c>) and the escape character itself are escaped
/// so a search term is matched literally instead of acting as a pattern.
/// </summary>
internal static class LikePattern
{
    public static string ContainsPattern(string term)
    {
        ArgumentNullException.ThrowIfNull(term);

        string escaped = term
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        return $"%{escaped}%";
    }
}
