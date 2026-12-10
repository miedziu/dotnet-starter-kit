using FSH.Framework.Core.Domain;

namespace FSH.Modules.Civic.Domain;

/// <summary>
/// One of the 41 electoral districts (okręgi wyborcze). Platform-wide reference
/// data - every visitor sees the same 41 rows, so the entity opts out of tenant
/// isolation with <see cref="IGlobalEntity"/>.
///
/// This is deliberately distinct from a TERC <see cref="District"/> (powiat):
/// an electoral district is an artificial constituency that groups several
/// powiaty, while a TERC district is an administrative unit.
/// </summary>
public sealed class ElectoralDistrict : AggregateRoot<Guid>, IGlobalEntity, ISoftDeletable
{
    /// <summary>District number, 1-41.</summary>
    public int Number { get; private set; }

    /// <summary>Display code, e.g. <c>PL-07</c>.</summary>
    public string Code { get; private set; } = default!;

    /// <summary>Display name.</summary>
    public string Name { get; private set; } = default!;

    /// <summary>City where the district office sits.</summary>
    public string? SeatCity { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedOnUtc { get; private set; }

    public string? DeletedBy { get; private set; }

    private ElectoralDistrict() { }

    /// <summary>
    /// Creates an electoral district. Seeding uses this; operators normally only
    /// edit the descriptive fields afterwards.
    /// </summary>
    public static ElectoralDistrict Create(int number, string name, string? seatCity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, 41);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new ElectoralDistrict
        {
            Id = Guid.CreateVersion7(),
            Number = number,
            Code = $"PL-{number:D2}",
            Name = name.Trim(),
            SeatCity = seatCity?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
        };
    }

    /// <summary>Updates the descriptive fields.</summary>
    public void Update(string name, string? seatCity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name.Trim();
        SeatCity = seatCity?.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Reverses a soft delete. Idempotent.</summary>
    public void Restore()
    {
        if (!IsDeleted) return;
        IsDeleted = false;
        DeletedOnUtc = null;
        DeletedBy = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
