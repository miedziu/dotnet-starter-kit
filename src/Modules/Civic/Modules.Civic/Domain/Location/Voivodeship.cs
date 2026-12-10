using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// A TERC voivodeship (województwo). Natural integer key: the 2-digit TERC code
/// (02, 04, ... 32). Platform-wide reference data.
/// </summary>
public sealed class Voivodeship : BaseEntity<int>, IGlobalEntity
{
    public string Name { get; private set; } = default!;

    private Voivodeship() { }

    public static Voivodeship Create(int code, string name)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(code, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Voivodeship
        {
            Id = code,
            Name = name.Trim(),
        };
    }
}
