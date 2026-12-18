using System.Globalization;

namespace FSH.Modules.Civic.Features.v1.Territories;

/// <summary>
/// Display labels for TERC communes. A commune name is disambiguated with its
/// TERC type in parentheses only when another remaining commune in the same
/// powiat shares the name (for example Sulechów (miasto) vs Sulechów (obszar
/// wiejski)).
/// </summary>
internal static class CommuneLabels
{
    public static string TypeLabel(int type) => type switch
    {
        1 => "gmina miejska",
        2 => "gmina wiejska",
        3 => "gmina miejsko-wiejska",
        4 => "miasto",
        5 => "obszar wiejski",
        8 => "dzielnica",
        9 => "delegatura",
        _ => type.ToString(CultureInfo.InvariantCulture),
    };

    public static string Format(string name, int type, bool disambiguate) =>
        disambiguate ? $"{name} ({TypeLabel(type)})" : name;
}
