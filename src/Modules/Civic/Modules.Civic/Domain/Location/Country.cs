using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// The root Territory level (the whole country). Exists as a row so a
/// Country-scoped proposal has a real territory node to reference.
/// </summary>
public sealed class Country : BaseEntity<int>, IGlobalEntity
{
    public const int PolandId = 1;

    public string Name { get; private set; } = default!;

    private Country() { }

    public static Country Create(int code, string name)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(code, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Country
        {
            Id = code,
            Name = name.Trim(),
        };
    }
}
