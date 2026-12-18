using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A city-level territory: an independent SIMC locality (a village, a town, a
/// Warsaw district or a delegatura) below its TERC commune. Natural integer key:
/// the 7-digit SIMC <c>SYM</c>. Platform-wide reference data.
/// </summary>
public sealed class City : BaseEntity<int>, IGlobalEntity
{
    public int CommuneCode { get; private set; }

    public string Name { get; private set; } = default!;

    /// <summary>SIMC locality kind (RM): 1 village, 95 Warsaw district, 96 town, 98 delegatura.</summary>
    public int Kind { get; private set; }

    private City() { }

    public static City Create(int code, int communeCode, string name, int kind)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(code, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(communeCode, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new City
        {
            Id = code,
            CommuneCode = communeCode,
            Name = name.Trim(),
            Kind = kind,
        };
    }
}
