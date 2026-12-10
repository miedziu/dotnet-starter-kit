using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A TERC commune (gmina). Natural integer key: the 7-digit TERC code
/// (<c>woj*100000 + pow*1000 + gmi*10 + rodz</c>). Platform-wide reference data.
/// </summary>
public sealed class Commune : BaseEntity<int>, IGlobalEntity
{
    public int DistrictCode { get; private set; }

    public string Name { get; private set; } = default!;

    /// <summary>TERC type code: 1 urban, 2 rural, 3 urban-rural, 4 city in urban-rural.</summary>
    public int Type { get; private set; }

    private Commune() { }

    public static Commune Create(int code, int districtCode, string name, int type)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(code, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(districtCode, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Commune
        {
            Id = code,
            DistrictCode = districtCode,
            Name = name.Trim(),
            Type = type,
        };
    }
}
